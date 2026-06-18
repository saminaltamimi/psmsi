using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace PSMSI.Xml
{
    /// <summary>
    /// Generates a WiX v3 Burn <c>Bundle</c> authoring document (issue #10). The bundle chains
    /// prerequisite redistributables ahead of the product MSI and uses the
    /// WixStandardBootstrapperApplication from WixBalExtension.
    /// </summary>
    public class BundleXmlGenerator
    {
        readonly XNamespace wixNamespace = "http://schemas.microsoft.com/wix/2006/wi";
        readonly XNamespace balNamespace = "http://schemas.microsoft.com/wix/BalExtension";

        public XDocument Generate(Models.Bundle bundle)
        {
            // Bootstrapper application: RtfLicense when a license file is supplied, otherwise a
            // license-free hyperlink BA so the bundle still builds without a EULA.
            var baRefId = string.IsNullOrEmpty(bundle.LicenseFile)
                ? "WixStandardBootstrapperApplication.HyperlinkLicense"
                : "WixStandardBootstrapperApplication.RtfLicense";

            var balApp = new XElement(balNamespace + "WixStandardBootstrapperApplication");
            if (!string.IsNullOrEmpty(bundle.LicenseFile))
            {
                balApp.Add(new XAttribute("LicenseFile", bundle.LicenseFile));
            }
            else
            {
                // Empty LicenseUrl suppresses the license link for prerequisite-only bundles.
                balApp.Add(new XAttribute("LicenseUrl", ""));
                balApp.Add(new XAttribute("SuppressOptionsUI", "yes"));
            }

            var baRef = new XElement(wixNamespace + "BootstrapperApplicationRef",
                new XAttribute("Id", baRefId),
                balApp);

            var chain = new XElement(wixNamespace + "Chain");

            if (bundle.Chain != null)
            {
                foreach (var package in bundle.Chain)
                {
                    chain.Add(BuildPackage(package));
                }
            }

            // The product MSI is always the last link in the chain.
            if (!string.IsNullOrEmpty(bundle.ProductMsi))
            {
                chain.Add(new XElement(wixNamespace + "MsiPackage",
                    new XAttribute("Id", "ProductMsi"),
                    new XAttribute("SourceFile", bundle.ProductMsi),
                    new XAttribute("Vital", "yes"),
                    new XAttribute("Compressed", "yes")));
            }

            var bundleNode = new XElement(wixNamespace + "Bundle",
                new XAttribute("Name", bundle.Name),
                new XAttribute("Version", bundle.Version.ToString()),
                new XAttribute("Manufacturer", bundle.Manufacturer),
                new XAttribute("UpgradeCode", bundle.UpgradeCode),
                baRef,
                chain);

            if (!string.IsNullOrEmpty(bundle.AboutUrl))
            {
                bundleNode.Add(new XAttribute("AboutUrl", bundle.AboutUrl));
            }
            if (!string.IsNullOrEmpty(bundle.HelpUrl))
            {
                bundleNode.Add(new XAttribute("HelpUrl", bundle.HelpUrl));
            }

            var wix = new XElement(wixNamespace + "Wix",
                new XAttribute(XNamespace.Xmlns + "bal", balNamespace.NamespaceName),
                bundleNode);

            return new XDocument(wix);
        }

        XElement BuildPackage(Models.BundlePackage package)
        {
            if (string.Equals(package.PackageType, "msi", StringComparison.OrdinalIgnoreCase))
            {
                var msi = new XElement(wixNamespace + "MsiPackage",
                    new XAttribute("Id", SafeId(package)),
                    new XAttribute("SourceFile", package.SourceFile),
                    new XAttribute("Vital", "yes"),
                    new XAttribute("Compressed", package.Compressed ? "yes" : "no"));
                if (!string.IsNullOrEmpty(package.DetectCondition))
                {
                    msi.Add(new XAttribute("InstallCondition", package.DetectCondition));
                }
                return msi;
            }

            // ExePackage redistributable (VC++, .NET runtime, etc.).
            var exe = new XElement(wixNamespace + "ExePackage",
                new XAttribute("Id", SafeId(package)),
                new XAttribute("SourceFile", package.SourceFile),
                new XAttribute("PerMachine", package.PerMachine ? "yes" : "no"),
                new XAttribute("Vital", "yes"),
                new XAttribute("Compressed", package.Compressed ? "yes" : "no"));

            if (!string.IsNullOrEmpty(package.InstallCommand))
            {
                exe.Add(new XAttribute("InstallCommand", package.InstallCommand));
            }
            if (!string.IsNullOrEmpty(package.RepairCommand))
            {
                exe.Add(new XAttribute("RepairCommand", package.RepairCommand));
            }
            if (!string.IsNullOrEmpty(package.UninstallCommand))
            {
                exe.Add(new XAttribute("UninstallCommand", package.UninstallCommand));
            }
            if (!string.IsNullOrEmpty(package.DetectCondition))
            {
                exe.Add(new XAttribute("DetectCondition", package.DetectCondition));
            }
            if (!string.IsNullOrEmpty(package.DownloadUrl))
            {
                exe.Add(new XAttribute("DownloadUrl", package.DownloadUrl));
            }

            // Treat each supplied non-zero exit code (e.g. 3010 reboot-required) as success.
            if (!string.IsNullOrEmpty(package.SuccessExitCodes))
            {
                foreach (var code in package.SuccessExitCodes.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    exe.Add(new XElement(wixNamespace + "ExitCode",
                        new XAttribute("Value", code.Trim()),
                        new XAttribute("Behavior", "success")));
                }
            }

            return exe;
        }

        static string SafeId(Models.BundlePackage package)
        {
            if (string.IsNullOrEmpty(package.Name)) return package.Id;
            var id = new System.Text.StringBuilder();
            foreach (var c in package.Name)
            {
                id.Append(char.IsLetterOrDigit(c) || c == '_' || c == '.' ? c : '_');
            }
            var result = id.ToString();
            // WiX Ids must start with a letter or underscore.
            return (char.IsDigit(result[0]) ? "_" + result : result);
        }
    }
}
