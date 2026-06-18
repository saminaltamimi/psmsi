using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace PSMSI.Xml
{
    public class WixXmlGenerator
    {
        XNamespace wixNamespace = "http://schemas.microsoft.com/wix/2006/wi";
        XNamespace fwNamespace = "http://schemas.microsoft.com/wix/FirewallExtension";
        private string _configurableDirectoryId;
        private bool _usesFirewall;

        private Dictionary<string, string> _files;
        private Dictionary<string, string> _directories;

        /// <summary>WiX extensions candle must load for the generated authoring (e.g. firewall, issue #4).</summary>
        public List<string> RequiredCandleExtensions { get; } = new List<string>();

        /// <summary>WiX extensions light must load for the generated authoring (e.g. firewall, issue #4).</summary>
        public List<string> RequiredLightExtensions { get; } = new List<string>();

        public XDocument Generate(Models.Installer installer)
        {
            _files = new Dictionary<string, string>();
            _directories = new Dictionary<string, string>();

            var packageNode = new XElement(wixNamespace + "Package",
                            new XAttribute("InstallScope", installer.RequiresElevation ? "perMachine" : "perUser"),
                            new XAttribute("InstallPrivileges", installer.RequiresElevation ? "elevated" : "limited"),
                            new XAttribute("Comments", installer.ProductName),
                            new XAttribute("InstallerVersion", "200"),
                            new XAttribute("Platform", installer.Platform)
                            );

            if (!string.IsNullOrEmpty(installer.Description))
            {
                packageNode.Add(new XAttribute("Description", installer.Description));
            }

            var powershellProperty = new XElement(wixNamespace + "Property",
                new XAttribute("Id", "POWERSHELL"),
                new XElement(wixNamespace + "RegistrySearch",
                    new XAttribute("Id", "POWERSHELL"),
                    new XAttribute("Type", "raw"),
                    new XAttribute("Root", "HKLM"),
                    new XAttribute("Key", @"SOFTWARE\Microsoft\PowerShell\1\ShellIds\Microsoft.PowerShell"),
                    new XAttribute("Name", "Path")));

            var mediaNode = new XElement(wixNamespace + "Media",
                            new XAttribute("Id", "1"),
                            new XAttribute("Cabinet", "cab1.cab"),
                            new XAttribute("EmbedCab", "yes")
                            );

            var targetDirNode = new XElement(wixNamespace + "Directory", new XAttribute("Id", "TARGETDIR"), new XAttribute("Name", "SourceDir"));

            var featureId = installer.ProductName.Replace(" ", "_").ToUpper();
            if (featureId.Length > 38)
            {
                featureId = featureId.Substring(0, 38);
            }
            var featureNode = new XElement(wixNamespace + "Feature", new XAttribute("Id", featureId), new XAttribute("Title", installer.ProductName), new XAttribute("Level", "1"));

            var productNode = new XElement(wixNamespace + "Product",
                        new XAttribute("Id", installer.ProductId),
                        new XAttribute("Language", 1033),
                        new XAttribute("Name", installer.ProductName),
                        new XAttribute("Version", installer.Version.ToString()),
                        new XAttribute("Manufacturer", installer.Manufacturer),
                        new XAttribute("UpgradeCode", installer.UpgradeCode),
                        packageNode,
                        powershellProperty,
                        mediaNode,
                        targetDirNode,
                        // Explicit major-upgrade semantics (issue #7): block downgrades, allow
                        // reinstall over the same version, and schedule RemoveExistingProducts
                        // afterInstallValidate so a failed upgrade leaves the prior version intact.
                        new XElement(wixNamespace + "MajorUpgrade",
                            new XAttribute("AllowDowngrades", "no"),
                            new XAttribute("AllowSameVersionUpgrades", "yes"),
                            new XAttribute("Schedule", "afterInstallValidate"),
                            new XAttribute("DowngradeErrorMessage", "A newer version of [ProductName] is already installed.")),
                        featureNode);

            if (!string.IsNullOrEmpty(installer.HelpLink))
            {
                productNode.Add(new XElement(wixNamespace + "Property", new XAttribute("Id", "ARPHELPLINK"), new XAttribute("Value", installer.HelpLink)));
            }

            if (!string.IsNullOrEmpty(installer.AboutLink))
            {
                productNode.Add(new XElement(wixNamespace + "Property", new XAttribute("Id", "ARPURLINFOABOUT"), new XAttribute("Value", installer.AboutLink)));
            }

            if (installer.AddRemoveProgramsIcon != null)
            {
                var iconId = "ico" + System.Guid.NewGuid().ToString("n");
                productNode.Add(new XElement(wixNamespace + "Icon", new XAttribute("Id", iconId), new XAttribute("SourceFile", installer.AddRemoveProgramsIcon.FullName)));
                productNode.Add(new XElement(wixNamespace + "Property", new XAttribute("Id", "ARPPRODUCTICON"), new XAttribute("Value", iconId)));
            }

            // MsiLogging policy (issue #9): emit a verbose log automatically (equivalent to /l*v).
            if (installer.MsiLogging)
            {
                productNode.Add(new XElement(wixNamespace + "Property",
                    new XAttribute("Id", "MsiLogging"),
                    new XAttribute("Value", "voicewarmupx")));
            }

            // Public properties for silent / command-line installs (issue #6). Secure="yes" makes
            // light add the property to SecureCustomProperties automatically, so it crosses into the
            // elevated execute sequence (required for per-machine silent installs via MECM/Intune).
            if (installer.Properties != null)
            {
                foreach (var property in installer.Properties)
                {
                    var propertyNode = new XElement(wixNamespace + "Property",
                        new XAttribute("Id", property.Name),
                        new XAttribute("Secure", property.Secure ? "yes" : "no"));
                    if (property.Value != null)
                    {
                        propertyNode.Add(new XAttribute("Value", property.Value));
                    }
                    productNode.Add(propertyNode);
                }
            }

            // Launch conditions: fail fast before any change (issue #5).
            if (installer.LaunchConditions != null)
            {
                foreach (var condition in installer.LaunchConditions)
                {
                    productNode.Add(new XElement(wixNamespace + "Condition",
                        new XAttribute("Message", condition.Message),
                        condition.Expression));
                }
            }

            if (installer.CustomActions != null)
            {
                var installExecuteNode = new XElement(wixNamespace + "InstallExecuteSequence");

                string previousUninstallActionId = null;
                string previousInstallActionId = null;
                foreach (var customAction in installer.CustomActions)
                {
                    // Base PowerShell.exe arguments. ExecutionPolicy is NO LONGER hardcoded to
                    // Bypass (issue #9); it comes from the action (default RemoteSigned) so signed
                    // script policy is honoured under WDAC / Constrained Language Mode.
                    if (string.IsNullOrEmpty(customAction.Arguments))
                    {
                        customAction.Arguments = "-NoProfile -WindowStyle Hidden -NonInteractive -InputFormat None";
                    }

                    var policy = string.IsNullOrEmpty(customAction.ExecutionPolicy) ? "RemoteSigned" : customAction.ExecutionPolicy;
                    var psArguments = $"{customAction.Arguments} -ExecutionPolicy {policy}";

                    // Deferred actions run between InstallInitialize and InstallFinalize, inside the
                    // installer transaction, so they roll back cleanly. Per-machine (elevated)
                    // installs run in the system context (Impersonate="no"); per-user installs
                    // impersonate the running user. Caller can override via -Impersonate.
                    bool impersonate = customAction.Impersonate ?? !installer.RequiresElevation;
                    var impersonateValue = impersonate ? "yes" : "no";

                    if (customAction.RunOnInstall)
                    {
                        // Paired rollback action (issue #9): scheduled immediately BEFORE the
                        // deferred action so Windows Installer reverts it (in reverse order) on
                        // failure. The rollback script must be a file included in the package.
                        if (!string.IsNullOrEmpty(customAction.RollbackFileId))
                        {
                            var rollbackId = customAction.Id + "ROLLBACK";
                            productNode.Add(new XElement(wixNamespace + "CustomAction",
                                new XAttribute("Id", rollbackId),
                                new XAttribute("Property", "POWERSHELL"),
                                new XAttribute("ExeCommand", $"{psArguments} -File \"[#{customAction.RollbackFileId}]\" {customAction.RollbackScriptArguments}"),
                                new XAttribute("Return", "ignore"),
                                new XAttribute("Execute", "rollback"),
                                new XAttribute("Impersonate", impersonateValue)));

                            var rollbackSequence = new XElement(wixNamespace + "Custom",
                                new XAttribute("Action", rollbackId),
                                new XAttribute("Before", customAction.Id + "INSTALL"));
                            rollbackSequence.Add("NOT Installed");
                            installExecuteNode.Add(rollbackSequence);
                        }

                        var customActionNode = new XElement(wixNamespace + "CustomAction",
                          new XAttribute("Id", customAction.Id + "INSTALL"),
                          new XAttribute("Property", "POWERSHELL"),
                          new XAttribute("ExeCommand", $"{psArguments} -File \"[#{customAction.FileId}]\" {customAction.ScriptArguments}"),
                          new XAttribute("Return", customAction.CheckReturnValue ? "check" : "ignore"),
                          new XAttribute("Execute", "deferred"),
                          new XAttribute("Impersonate", impersonateValue));

                        productNode.Add(customActionNode);

                        var customActionSequence = new XElement(wixNamespace + "Custom",
                            new XAttribute("Action", customAction.Id + "INSTALL"),
                            new XAttribute("After", previousInstallActionId ?? "InstallFiles"));

                        customActionSequence.Add("NOT Installed");

                        installExecuteNode.Add(customActionSequence);

                        previousInstallActionId = customAction.Id + "INSTALL";
                    }

                    if (customAction.RunOnUninstall)
                    {
                        var customActionNode = new XElement(wixNamespace + "CustomAction",
                          new XAttribute("Id", customAction.Id + "UNINSTALL"),
                          new XAttribute("Property", "POWERSHELL"),
                          new XAttribute("ExeCommand", $"{psArguments} -File \"[#{customAction.FileId}]\" {customAction.ScriptArguments}"),
                          new XAttribute("Return", customAction.CheckReturnValue ? "check" : "ignore"),
                          new XAttribute("Execute", "deferred"),
                          new XAttribute("Impersonate", impersonateValue));

                        productNode.Add(customActionNode);

                        var schedule = previousUninstallActionId == null ? new XAttribute("Before", "RemoveFiles") : new XAttribute("After", previousUninstallActionId);

                        var customActionSequence = new XElement(wixNamespace + "Custom",
                            new XAttribute("Action", customAction.Id + "UNINSTALL"),
                            schedule);

                        customActionSequence.Add("Installed");

                        installExecuteNode.Add(customActionSequence);

                        previousUninstallActionId = customAction.Id + "UNINSTALL";
                    }
                }

                productNode.Add(installExecuteNode);
            }

            foreach (var item in installer.Content)
            {
                PopulateFileDictionary(item);
            }

            foreach (var item in installer.Content)
            {
                GenerateContentXml(item, installer, productNode, featureNode, targetDirNode, "");
            }

            GenerateUserInterface(installer, productNode, featureNode, targetDirNode);

            var wixRoot = new XElement(wixNamespace + "Wix", productNode);
            if (_usesFirewall)
            {
                wixRoot.Add(new XAttribute(XNamespace.Xmlns + "fw", fwNamespace.NamespaceName));
            }

            return new XDocument(wixRoot);
        }

        private void PopulateFileDictionary(object item)
        {
            if (item is Models.Directory directory)
            {
                _directories.Add(directory.Id, directory.Name);

                if (directory.Content != null)
                {
                    foreach (var content in directory.Content)
                    {
                        PopulateFileDictionary(content);
                    }
                }
            }

            if (item is Models.File file)
            {
                _files.Add(file.Id, file.Source);
            }

            // A service brings its own executable; register its file id so [#id] references resolve
            // and ids stay unique.
            if (item is Models.Service service)
            {
                _files.Add(service.FileId, service.Source);
            }
        }

        private void GenerateContentXml(object item, Models.Installer installer, XElement productNode, XElement featureNode, XElement directoryNode, string installPath)
        {
            switch (item.GetType().Name)
            {
                case nameof(Models.Directory):
                    GenerateDirectoryXml(item as Models.Directory, installer, productNode, featureNode, directoryNode, installPath);
                    break;
                case nameof(Models.File):
                    GenerateFileXml(item as Models.File, installer, productNode, featureNode, directoryNode, installPath);
                    break;
                case nameof(Models.Shortcut):
                    GenerateShortcutXml(item as Models.Shortcut, installer, productNode, featureNode, directoryNode);
                    break;
                case nameof(Models.RegistryKey):
                    GenerateRegistryKeyXml(item as Models.RegistryKey, installer, productNode, featureNode, directoryNode);
                    break;
                case nameof(Models.Service):
                    GenerateServiceXml(item as Models.Service, installer, productNode, featureNode, directoryNode);
                    break;
                case nameof(Models.EnvironmentVariable):
                    GenerateEnvironmentVariableXml(item as Models.EnvironmentVariable, installer, productNode, featureNode, directoryNode);
                    break;
                case nameof(Models.FirewallException):
                    GenerateFirewallExceptionXml(item as Models.FirewallException, installer, productNode, featureNode, directoryNode);
                    break;
            }
        }

        // --- Windows Firewall rules (issue #4) ---
        private void GenerateFirewallExceptionXml(Models.FirewallException firewall, Models.Installer installer, XElement productNode, XElement featureNode, XElement parentDirectory)
        {
            _usesFirewall = true;
            if (!RequiredCandleExtensions.Contains("WixFirewallExtension.dll")) RequiredCandleExtensions.Add("WixFirewallExtension.dll");
            if (!RequiredLightExtensions.Contains("WixFirewallExtension")) RequiredLightExtensions.Add("WixFirewallExtension");

            var componentId = "cmp" + Guid.NewGuid().ToString("n");

            var firewallXml = new XElement(fwNamespace + "FirewallException",
                new XAttribute("Id", "fw" + Guid.NewGuid().ToString("n")),
                new XAttribute("Name", firewall.Name),
                new XAttribute("Scope", firewall.Scope),
                new XAttribute("Profile", firewall.Profile),
                new XAttribute("IgnoreFailure", firewall.IgnoreFailure ? "yes" : "no"));

            if (!string.IsNullOrEmpty(firewall.Port))
            {
                firewallXml.Add(new XAttribute("Port", firewall.Port));
            }
            if (!string.IsNullOrEmpty(firewall.Protocol))
            {
                firewallXml.Add(new XAttribute("Protocol", firewall.Protocol));
            }
            if (!string.IsNullOrEmpty(firewall.Program))
            {
                firewallXml.Add(new XAttribute("Program", firewall.Program));
            }

            // The firewall element cannot be a KeyPath, so anchor the component with a marker
            // registry value in the matching hive for the install scope.
            var root = installer.RequiresElevation ? "HKLM" : "HKCU";
            var keyPath = new XElement(wixNamespace + "RegistryValue",
                new XAttribute("Root", root),
                new XAttribute("Key", $"Software\\{installer.Manufacturer}\\{installer.ProductName}\\Firewall"),
                new XAttribute("Name", firewall.Name),
                new XAttribute("Type", "integer"),
                new XAttribute("Value", "1"),
                new XAttribute("KeyPath", "yes"));

            var componentXml = new XElement(wixNamespace + "Component",
                new XAttribute("Id", componentId),
                new XAttribute("Guid", "*"),
                firewallXml,
                keyPath);

            parentDirectory.Add(componentXml);
            featureNode.Add(new XElement(wixNamespace + "ComponentRef", new XAttribute("Id", componentId)));
        }

        private void GenerateDirectoryXml(Models.Directory directory, Models.Installer installer, XElement productNode, XElement featureNode, XElement parentDirectory, string installPath)
        {
            var directoryXml = new XElement(wixNamespace + "Directory", new XAttribute("Id", directory.Id), new XAttribute("Name", directory.Name));
            var childPath = installPath + "\\" + directory.Name;
            if (directory.Content != null)
            {
                foreach (var item in directory.Content)
                {
                    GenerateContentXml(item, installer, productNode, featureNode, directoryXml, childPath);
                }
            }

            if (directory.Configurable)
            {
                if (string.IsNullOrEmpty(_configurableDirectoryId))
                {
                    _configurableDirectoryId = directory.Id;
                }
                else
                {
                    throw new System.Exception("You cannot specify more than one configurable directory. Remove the -Configurable switch from one of your New-InstallerDirectory calls.");
                }
            }

            parentDirectory.Add(directoryXml);
        }

        private void GenerateFileXml(Models.File file, Models.Installer installer, XElement productNode, XElement featureNode, XElement parentDirectory, string installPath)
        {
            // Deterministic, content-hashed component identity (issue #7): derive a stable GUID and
            // id from the upgrade code + install location so they stay constant across builds and
            // versions (patch/repair depends on this). Previously both were a fresh Guid per build.
            var fileName = System.IO.Path.GetFileName(file.Source);
            var seed = $"{installer.UpgradeCode}|{installPath}\\{fileName}";
            var guid = DeterministicGuid(seed);
            var componentId = "cmp" + guid.ToString("n");

            // For a per-user install a component that lands in the user profile must use an HKCU
            // registry KeyPath (ICE38/ICE57, issue #7); a component with both a file and a registry
            // keypath needs an explicit GUID (which the deterministic value above supplies).
            // Per-machine installs keep the file as the KeyPath.
            bool perUser = !installer.RequiresElevation;

            var componentXml = new XElement(wixNamespace + "Component",
                new XAttribute("Id", componentId),
                new XAttribute("Guid", guid.ToString("D").ToUpperInvariant()),
                new XElement(wixNamespace + "File",
                    new XAttribute("Id", file.Id),
                    new XAttribute("Source", file.Source),
                    new XAttribute("KeyPath", perUser ? "no" : "yes"),
                    new XAttribute("Compressed", "yes"),
                    new XAttribute("Checksum", "yes")));

            if (perUser)
            {
                componentXml.Add(new XElement(wixNamespace + "RegistryValue",
                    new XAttribute("Root", "HKCU"),
                    new XAttribute("Key", $"Software\\{installer.Manufacturer}\\{installer.ProductName}\\Components"),
                    new XAttribute("Name", guid.ToString("n")),
                    new XAttribute("Type", "integer"),
                    new XAttribute("Value", "1"),
                    new XAttribute("KeyPath", "yes")));
            }

            MarkWin64(componentXml, installer);

            var componentRefXml = new XElement(wixNamespace + "ComponentRef", new XAttribute("Id", componentId));

            parentDirectory.Add(componentXml);
            featureNode.Add(componentRefXml);
        }

        /// <summary>
        /// Derives a stable GUID from a seed string (MD5 of the UTF-8 bytes). Used for
        /// deterministic, content-hashed component identity (issue #7).
        /// </summary>
        private static Guid DeterministicGuid(string seed)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create())
            {
                return new Guid(md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(seed)));
            }
        }

        private static bool IsWin64(string platform)
        {
            switch ((platform ?? string.Empty).ToLowerInvariant())
            {
                case "x64":
                case "ia64":
                case "intel64":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Marks a component 64-bit when the installer targets a 64-bit platform (issue #11).</summary>
        private static void MarkWin64(XElement component, Models.Installer installer)
        {
            if (IsWin64(installer.Platform))
            {
                component.Add(new XAttribute("Win64", "yes"));
            }
        }

        private void GenerateShortcutXml(Models.Shortcut shortcut, Models.Installer installer, XElement productNode, XElement featureNode, XElement parentDirectory)
        {
            var componentId = "cmp" + System.Guid.NewGuid().ToString("n");

            var shortcutXml = new XElement(wixNamespace + "Shortcut",
                    new XAttribute("Id", "sht" + System.Guid.NewGuid().ToString("n")),
                    new XAttribute("Name", shortcut.Name),
                    new XAttribute("Show", shortcut.Show)
                    );

            var target = string.IsNullOrEmpty(shortcut.DirectoryId) ? new XAttribute("Target", $"[#{shortcut.FileId}]") : new XAttribute("Target", $"[{shortcut.DirectoryId}]");
            XAttribute arguments = null;

            if (shortcut.Arguments != null)
            {
                arguments = new XAttribute("Arguments", shortcut.Arguments);
            }

            if (!string.IsNullOrEmpty(shortcut.FileId) && _files.ContainsKey(shortcut.FileId))
            {
                var filePath = _files[shortcut.FileId];

                if (filePath.ToLower().EndsWith(".ps1"))
                {
                    target = new XAttribute("Target", "[POWERSHELL]");
                    arguments = new XAttribute("Arguments", $"-File \"[#{shortcut.FileId}]\" {shortcut.Arguments}");
                }
            }

            if (arguments != null)
            {
                shortcutXml.Add(arguments);
            }

            shortcutXml.Add(target);

            if (shortcut.WorkingDirectory != null)
            {
                shortcutXml.Add(new XAttribute("WorkingDirectory", shortcut.WorkingDirectory));
            }

            if (shortcut.IconPath != null)
            {
                var iconId = "ico" + System.Guid.NewGuid().ToString("n");

                var iconXml = new XElement(wixNamespace + "Icon",
                    new XAttribute("Id", iconId),
                    new XAttribute("SourceFile", shortcut.IconPath));

                shortcutXml.Add(new XAttribute("Icon", iconId));
                productNode.Add(iconXml);
            }

            // Stable component GUID (issue #7): "*" derives a deterministic GUID from the
            // component KeyPath (the HKCU RegistryValue below) so it stays constant across
            // versions and patch/repair works. Previously this was a fresh Guid per build.
            var componentXml = new XElement(wixNamespace + "Component",
                new XAttribute("Id", componentId),
                new XAttribute("Guid", "*"),
                shortcutXml,
                new XElement(wixNamespace + "RegistryValue",
                    new XAttribute("Root", "HKCU"),
                    new XAttribute("Key", $"Software\\{installer.Manufacturer}\\{installer.ProductName}"),
                    new XAttribute("Name", "installed"),
                    new XAttribute("Type", "integer"),
                    new XAttribute("Value", "1"),
                    new XAttribute("KeyPath", "yes"))
                );

            MarkWin64(componentXml, installer);

            var componentRefXml = new XElement(wixNamespace + "ComponentRef", new XAttribute("Id", componentId));

            parentDirectory.Add(componentXml);
            featureNode.Add(componentRefXml);
        }

        // --- Registry keys/values (issue #1) ---
        private void GenerateRegistryKeyXml(Models.RegistryKey registry, Models.Installer installer, XElement productNode, XElement featureNode, XElement parentDirectory)
        {
            var componentId = "cmp" + Guid.NewGuid().ToString("n");

            // The registry value is the component KeyPath, so the write installs, repairs and
            // uninstalls with the component (Guid="*" derives a stable id from that KeyPath).
            var registryValue = new XElement(wixNamespace + "RegistryValue",
                new XAttribute("Root", registry.Root),
                new XAttribute("Key", registry.Key),
                new XAttribute("Type", registry.Type),
                new XAttribute("KeyPath", "yes"));

            if (!string.IsNullOrEmpty(registry.Name))
            {
                registryValue.Add(new XAttribute("Name", registry.Name));
            }

            if (registry.Value != null)
            {
                registryValue.Add(new XAttribute("Value", registry.Value));
            }

            var componentXml = new XElement(wixNamespace + "Component",
                new XAttribute("Id", componentId),
                new XAttribute("Guid", "*"),
                registryValue);

            parentDirectory.Add(componentXml);
            featureNode.Add(new XElement(wixNamespace + "ComponentRef", new XAttribute("Id", componentId)));
        }

        // --- Windows services (issue #2) ---
        private void GenerateServiceXml(Models.Service service, Models.Installer installer, XElement productNode, XElement featureNode, XElement parentDirectory)
        {
            var componentId = "cmp" + Guid.NewGuid().ToString("n");

            // WiX requires ServiceInstall/ServiceControl to live in the same component as the
            // service executable, which is the component KeyPath.
            var fileXml = new XElement(wixNamespace + "File",
                new XAttribute("Id", service.FileId),
                new XAttribute("Source", service.Source),
                new XAttribute("KeyPath", "yes"),
                new XAttribute("Compressed", "yes"),
                new XAttribute("Checksum", "yes"));

            var serviceInstall = new XElement(wixNamespace + "ServiceInstall",
                new XAttribute("Id", "si" + Guid.NewGuid().ToString("n")),
                new XAttribute("Name", service.Name),
                new XAttribute("DisplayName", service.DisplayName),
                new XAttribute("Type", "ownProcess"),
                new XAttribute("Start", service.Start),
                new XAttribute("ErrorControl", service.ErrorControl),
                new XAttribute("Vital", service.Vital ? "yes" : "no"));

            if (!string.IsNullOrEmpty(service.Description))
            {
                serviceInstall.Add(new XAttribute("Description", service.Description));
            }
            if (!string.IsNullOrEmpty(service.Account))
            {
                serviceInstall.Add(new XAttribute("Account", service.Account));
            }
            if (!string.IsNullOrEmpty(service.Password))
            {
                serviceInstall.Add(new XAttribute("Password", service.Password));
            }
            if (!string.IsNullOrEmpty(service.Arguments))
            {
                serviceInstall.Add(new XAttribute("Arguments", service.Arguments));
            }
            if (service.Interactive)
            {
                serviceInstall.Add(new XAttribute("Interactive", "yes"));
            }
            if (service.Dependencies != null)
            {
                foreach (var dependency in service.Dependencies)
                {
                    serviceInstall.Add(new XElement(wixNamespace + "ServiceDependency", new XAttribute("Id", dependency)));
                }
            }

            // Stop and remove on uninstall; start on install unless suppressed.
            var serviceControl = new XElement(wixNamespace + "ServiceControl",
                new XAttribute("Id", "sc" + Guid.NewGuid().ToString("n")),
                new XAttribute("Name", service.Name),
                new XAttribute("Stop", "both"),
                new XAttribute("Remove", "uninstall"),
                new XAttribute("Wait", "yes"));

            if (service.StartOnInstall)
            {
                serviceControl.Add(new XAttribute("Start", "install"));
            }

            var componentXml = new XElement(wixNamespace + "Component",
                new XAttribute("Id", componentId),
                new XAttribute("Guid", "*"),
                fileXml,
                serviceInstall,
                serviceControl);

            parentDirectory.Add(componentXml);
            featureNode.Add(new XElement(wixNamespace + "ComponentRef", new XAttribute("Id", componentId)));
        }

        // --- Environment variables / PATH (issue #3) ---
        private void GenerateEnvironmentVariableXml(Models.EnvironmentVariable environment, Models.Installer installer, XElement productNode, XElement featureNode, XElement parentDirectory)
        {
            var componentId = "cmp" + Guid.NewGuid().ToString("n");

            var environmentXml = new XElement(wixNamespace + "Environment",
                new XAttribute("Id", "env" + Guid.NewGuid().ToString("n")),
                new XAttribute("Name", environment.Name),
                new XAttribute("Action", environment.Action),
                new XAttribute("Part", environment.Part),
                new XAttribute("System", environment.System ? "yes" : "no"),
                new XAttribute("Permanent", environment.Permanent ? "yes" : "no"));

            if (environment.Value != null)
            {
                environmentXml.Add(new XAttribute("Value", environment.Value));
            }

            // An Environment element cannot be a KeyPath, so pair it with a marker registry value
            // (in the matching hive for the scope) that anchors the component.
            var root = environment.System ? "HKLM" : "HKCU";
            var keyPath = new XElement(wixNamespace + "RegistryValue",
                new XAttribute("Root", root),
                new XAttribute("Key", $"Software\\{installer.Manufacturer}\\{installer.ProductName}\\Environment"),
                new XAttribute("Name", environment.Name),
                new XAttribute("Type", "integer"),
                new XAttribute("Value", "1"),
                new XAttribute("KeyPath", "yes"));

            var componentXml = new XElement(wixNamespace + "Component",
                new XAttribute("Id", componentId),
                new XAttribute("Guid", "*"),
                environmentXml,
                keyPath);

            parentDirectory.Add(componentXml);
            featureNode.Add(new XElement(wixNamespace + "ComponentRef", new XAttribute("Id", componentId)));
        }

        private void GenerateUserInterface(Models.Installer installer, XElement productNode, XElement featureNode, XElement parentDirectory)
        {
            var userInterface = installer.UserInterface;
            if (userInterface == null) return;

            var uiXml = new XElement(wixNamespace + "UI");

            if (!string.IsNullOrEmpty(userInterface.ExitDialogText))
            {
                var element = new XElement(wixNamespace + "Property",
                    new XAttribute("Id", "WIXUI_EXITDIALOGOPTIONALTEXT"),
                    new XAttribute("Value", userInterface.ExitDialogText));

                productNode.Add(element);
            }

            if (userInterface.Eula != null)
            {
                productNode.Add(new XElement(wixNamespace + "WixVariable", new XAttribute("Id", "WixUILicenseRtf"), new XAttribute("Value", userInterface.Eula)));
            }

            if (userInterface.ExclamationIcon != null)
            {
                productNode.Add(new XElement(wixNamespace + "WixVariable", new XAttribute("Id", "WixUIExclamationIco"), new XAttribute("Value", userInterface.ExclamationIcon)));
            }

            if (userInterface.TopBanner != null)
            {
                productNode.Add(new XElement(wixNamespace + "WixVariable", new XAttribute("Id", "WixUIBannerBmp"), new XAttribute("Value", userInterface.TopBanner)));
            }

            if (userInterface.WelcomeAndCompletionBackground != null)
            {
                productNode.Add(new XElement(wixNamespace + "WixVariable", new XAttribute("Id", "WixUIDialogBmp"), new XAttribute("Value", userInterface.WelcomeAndCompletionBackground)));
            }

            if (userInterface.InformationIcon != null)
            {
                productNode.Add(new XElement(wixNamespace + "WixVariable", new XAttribute("Id", "WixUIInfoIco"), new XAttribute("Value", userInterface.InformationIcon)));
            }

            if (userInterface.NewIcon != null)
            {
                productNode.Add(new XElement(wixNamespace + "WixVariable", new XAttribute("Id", "WixUINewIco"), new XAttribute("Value", userInterface.NewIcon)));
            }

            if (userInterface.UpIcon != null)
            {
                productNode.Add(new XElement(wixNamespace + "WixVariable", new XAttribute("Id", "WixUIUpIco"), new XAttribute("Value", userInterface.UpIcon)));
            }

            if (string.IsNullOrEmpty(_configurableDirectoryId) && userInterface.Eula != null)
            {
                uiXml.Add(new XElement(wixNamespace + "UIRef", new XAttribute("Id", "WixUI_Minimal")));
            }
            else if (!string.IsNullOrEmpty(_configurableDirectoryId))
            {
                productNode.Add(new XElement(wixNamespace + "Property", new XAttribute("Id", "WIXUI_INSTALLDIR"), new XAttribute("Value", _configurableDirectoryId)));
                uiXml.Add(new XElement(wixNamespace + "UIRef", new XAttribute("Id", "WixUI_InstallDir")));
                if (userInterface.Eula == null)
                {
                    uiXml.Add(new XElement(wixNamespace + "Publish",
                        new XAttribute("Dialog", "WelcomeDlg"),
                        new XAttribute("Control", "Next"),
                        new XAttribute("Event", "NewDialog"),
                        new XAttribute("Value", "InstallDirDlg"),
                        new XAttribute("Order", "2"),
                        1));
                    uiXml.Add(new XElement(wixNamespace + "Publish",
                        new XAttribute("Dialog", "InstallDirDlg"),
                        new XAttribute("Control", "Back"),
                        new XAttribute("Event", "NewDialog"),
                        new XAttribute("Value", "WelcomeDlg"),
                        new XAttribute("Order", "2"),
                        1));
                }
            }

            productNode.Add(uiXml);
        }


    }
}
