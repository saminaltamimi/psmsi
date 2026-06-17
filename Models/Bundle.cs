using System;
using System.IO;

namespace PSMSI.Models
{
    /// <summary>
    /// A Burn bundle (issue #10): a self-contained bootstrapper EXE that chains prerequisite
    /// redistributables (.NET runtime, VC++ redist, etc.) ahead of the product MSI. Built with
    /// the bundled WiX v3 Burn engine + WixBalExtension.
    /// </summary>
    public class Bundle
    {
        public string Name { get; set; }
        public Version Version { get; set; } = new Version(1, 0);
        public string Manufacturer { get; set; } = "Ironman Software, LLC";
        public Guid UpgradeCode { get; set; }
        public DirectoryInfo OutputDirectory { get; set; }

        public string AboutUrl { get; set; }
        public string HelpUrl { get; set; }

        /// <summary>License RTF/TXT shown by the WixStandardBootstrapperApplication (optional).</summary>
        public string LicenseFile { get; set; }

        /// <summary>
        /// The ordered chain: prerequisites first, then the product MSI. The product MSI is
        /// supplied separately via <see cref="ProductMsi"/> and appended last.
        /// </summary>
        public BundlePackage[] Chain { get; set; }

        /// <summary>Path to the product MSI produced by New-Installer. Appended to the end of the chain.</summary>
        public string ProductMsi { get; set; }

        // --- Authenticode signing (shared with issue #8) ---
        public string CertificateThumbprint { get; set; }
        public string TimestampUrl { get; set; }
        public string SignToolPath { get; set; }
        public string FileDigestAlgorithm { get; set; } = "sha256";
    }
}
