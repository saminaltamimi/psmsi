using System;

namespace PSMSI.Models
{
    /// <summary>
    /// One link in a Burn bundle chain (issue #10). Either a prerequisite redistributable
    /// (ExePackage / MsiPackage such as the .NET runtime or VC++ redist) or the product MSI.
    /// </summary>
    public class BundlePackage
    {
        public string Id { get; private set; } = "pkg" + Guid.NewGuid().ToString("N");

        /// <summary>Friendly name, used for the generated package Id and logging.</summary>
        public string Name { get; set; }

        /// <summary>Local path to the installer payload (.exe or .msi).</summary>
        public string SourceFile { get; set; }

        /// <summary>
        /// Package kind. "exe" for redistributable bootstrappers (VC++, .NET), "msi" for
        /// Windows Installer packages (including the product MSI).
        /// </summary>
        public string PackageType { get; set; } = "exe";

        /// <summary>Silent install arguments for ExePackage redistributables (e.g. "/install /quiet /norestart").</summary>
        public string InstallCommand { get; set; }

        /// <summary>Silent repair arguments for ExePackage redistributables.</summary>
        public string RepairCommand { get; set; }

        /// <summary>Silent uninstall arguments for ExePackage redistributables.</summary>
        public string UninstallCommand { get; set; }

        /// <summary>
        /// Burn DetectCondition: a condition that evaluates true when the package is already
        /// present, so Burn can skip it (e.g. a registry search variable for the VC++ redist).
        /// </summary>
        public string DetectCondition { get; set; }

        /// <summary>Optional URL Burn uses to download the payload when it is not embedded.</summary>
        public string DownloadUrl { get; set; }

        /// <summary>Install for all users (per-machine). Prerequisite redists are normally per-machine.</summary>
        public bool PerMachine { get; set; } = true;

        /// <summary>Whether the payload is compressed (embedded) into the bundle. Default true.</summary>
        public bool Compressed { get; set; } = true;

        /// <summary>Exit codes (besides 0) that should be treated as success, e.g. "3010" for reboot-required.</summary>
        public string SuccessExitCodes { get; set; } = "3010";
    }
}
