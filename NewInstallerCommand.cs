using PSMSI.Models;
using PSMSI.Wix;
using PSMSI.Xml;
using System;
using System.IO;
using System.Linq;
using System.Management.Automation;

namespace PSMSI
{
    [Cmdlet(VerbsCommon.New, "Installer")]
    public class NewInstallerCommand : PSCmdlet
    {
        [Parameter(Mandatory = true)]
        public string ProductName { get; set; }
        [Parameter()]
        public string Description { get; set; }
        [Parameter()]
        public Version Version { get; set; } = new Version(1, 0);
        [Parameter()]
        public string Manufacturer { get; set; } = "Ironman Software, LLC";
        [Parameter(Mandatory = true)]
        public Guid UpgradeCode { get; set; }

        [Parameter]
        public string ProductId { get; set; } = "*";

        [Parameter()]
        [ValidateSet("x86", "x64", "ia64", "arm", "intel", "intel64")]
        public string Platform { get; set; } = "x86";
        [Parameter(Mandatory = true)]
        public DirectoryInfo OutputDirectory { get; set; }
        [Parameter(Mandatory = true)]
        public ScriptBlock Content { get; set; }
        [Parameter()]
        public string HelpLink { get; set; }
        [Parameter()]
        public string AboutLink { get; set; }
        [Parameter()]
        public SwitchParameter RequiresElevation { get; set; }
        [Parameter()]
        public UserInterface UserInterface { get; set; }
        [Parameter()]
        public FileInfo AddRemoveProgramsIcon { get; set; }
        [Parameter()]
        public CustomAction[] CustomAction { get; set; }

        // --- Authenticode signing (issue #8) ---

        /// <summary>
        /// SHA1 thumbprint of the code-signing certificate (in the CurrentUser or LocalMachine "My"
        /// store). When supplied, the produced MSI is Authenticode-signed via the Windows signing API
        /// (no Windows SDK / signtool.exe required). The embedded cabinet is covered by the MSI
        /// signature, so no separate CAB signing pass is required.
        /// </summary>
        [Parameter()]
        public string CertificateThumbprint { get; set; }

        /// <summary>
        /// RFC3161 timestamp server URL. When set the signature is timestamped so it survives
        /// certificate expiry. Defaults to the DigiCert RFC3161 service.
        /// </summary>
        [Parameter()]
        public string TimestampUrl { get; set; } = "http://timestamp.digicert.com";

        /// <summary>File/timestamp digest algorithm used when signing. Defaults to sha256.</summary>
        [Parameter()]
        [ValidateSet("sha1", "sha256", "sha384", "sha512")]
        public string FileDigestAlgorithm { get; set; } = "sha256";

        /// <summary>
        /// Sets the Windows Installer <c>MsiLogging</c> policy on the package so a verbose log
        /// (equivalent to <c>/l*v</c>) is written automatically during install/uninstall.
        /// </summary>
        [Parameter()]
        public SwitchParameter MsiLogging { get; set; }

        [Parameter()]
        public Condition[] LaunchCondition { get; set; }

        [Parameter()]
        public Property[] Property { get; set; }

        protected override void ProcessRecord()
        {
            var installer = new Models.Installer
            {
                ProductName = ProductName,
                Description = Description,
                Version = Version,
                Manufacturer = Manufacturer,
                UpgradeCode = UpgradeCode,
                Platform = Platform,
                OutputDirectory = OutputDirectory,
                Content = Content?.Invoke().Select(m => m.BaseObject),
                HelpLink = HelpLink,
                AboutLink = AboutLink,
                RequiresElevation = RequiresElevation,
                UserInterface = UserInterface,
                AddRemoveProgramsIcon = AddRemoveProgramsIcon,
                CustomActions = CustomAction,
                ProductId = ProductId,
                CertificateThumbprint = CertificateThumbprint,
                TimestampUrl = TimestampUrl,
                FileDigestAlgorithm = FileDigestAlgorithm,
                MsiLogging = MsiLogging,
                LaunchConditions = LaunchCondition,
                Properties = Property
            };

            if (!OutputDirectory.Exists)
            {
                OutputDirectory.Create();
            }

            // Report the pinned WiX toolset version and warn on drift (issue #10).
            if (!Wix.WixToolset.VerifyPinnedVersion(out var wixVersion))
            {
                WriteWarning($"Bundled WiX toolset version '{wixVersion ?? "unknown"}' does not match the " +
                             $"pinned version '{Wix.WixToolset.PinnedVersion}'. See docs/WIX-VERSION.md.");
            }
            else
            {
                WriteVerbose($"Using pinned WiX toolset {wixVersion}.");
            }

            var wxsFile = Path.Combine(OutputDirectory.FullName, $"{ProductName}.{Version}.{Platform}.wxs");

            var generator = new WixXmlGenerator();
            var document = generator.Generate(installer);
            document.Save(wxsFile);

            var wxsObjFile = Path.Combine(OutputDirectory.FullName, $"{ProductName}.{Version}.{Platform}.wxsobj");
            var msiFile = Path.Combine(OutputDirectory.FullName, $"{ProductName}.{Version}.{Platform}.msi");

            var candle = new Candle();
            var candleOptions = new CandleOption
            {
                WxsFile = wxsFile,
                WxsObjFile = wxsObjFile,
                Extensions = generator.RequiredCandleExtensions
            };

            var result = candle.Run(candleOptions);
            if (!result.Success)
            {
                throw new Exception(result.Output);
            }
            else
            {
                WriteVerbose(result.Output);
            }

            var light = new Light();
            var lightOptions = new LightOptions
            {
                MsiFileName = msiFile,
                OutputDirectory = OutputDirectory.FullName,
                WixObjFile = wxsObjFile,
                Extensions = generator.RequiredLightExtensions
            };

            result = light.Run(lightOptions);

            if (!result.Success)
            {
                throw new Exception(result.Output);
            }
            else
            {
                WriteVerbose(result.Output);
            }

            // --- Authenticode signing (issue #8) ---
            if (!string.IsNullOrEmpty(CertificateThumbprint))
            {
                var signTool = new SignTool();
                var signResult = signTool.Run(new SignToolOptions
                {
                    FilePath = msiFile,
                    CertificateThumbprint = CertificateThumbprint,
                    TimestampUrl = TimestampUrl,
                    DigestAlgorithm = FileDigestAlgorithm,
                    Verbose = true
                });

                if (!signResult.Success)
                {
                    throw new Exception(
                        "Authenticode signing failed. The unsigned MSI was produced but is NOT signed.\r\n" +
                        signResult.Output + "\r\n" + signResult.Error);
                }

                WriteVerbose(signResult.Output);
                WriteVerbose($"Signed '{msiFile}' with certificate {CertificateThumbprint}. " +
                             "The embedded cabinet is covered by the MSI signature.");
            }

            // --- MSI logging guidance (issue #9) ---
            if (MsiLogging)
            {
                WriteVerbose("MsiLogging policy is enabled; Windows Installer writes a verbose log " +
                             "automatically (see %TEMP% for MSI*.LOG).");
            }
            WriteVerbose($"To capture a verbose install log manually, run: " +
                         $"msiexec /i \"{msiFile}\" /l*v install.log");
        }
    }
}
