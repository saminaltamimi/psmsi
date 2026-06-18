using System.Management.Automation;

namespace PSMSI
{
    /// <summary>
    /// Defines a prerequisite redistributable (e.g. the .NET runtime or a VC++ redist) for a
    /// Burn bundle chain (issue #10). Pass the results to New-InstallerBundle -Chain.
    /// </summary>
    [Cmdlet(VerbsCommon.New, "InstallerPrerequisite")]
    public class NewInstallerPrerequisiteCommand : PSCmdlet
    {
        /// <summary>Friendly name; also used to derive the package Id.</summary>
        [Parameter(Mandatory = true)]
        public string Name { get; set; }

        /// <summary>Local path to the redistributable payload (.exe or .msi).</summary>
        [Parameter(Mandatory = true)]
        public string SourceFile { get; set; }

        /// <summary>Payload type: "exe" (default) or "msi".</summary>
        [Parameter]
        [ValidateSet("exe", "msi")]
        public string PackageType { get; set; } = "exe";

        /// <summary>Silent install arguments, e.g. "/install /quiet /norestart".</summary>
        [Parameter]
        public string InstallCommand { get; set; }

        [Parameter]
        public string RepairCommand { get; set; }

        [Parameter]
        public string UninstallCommand { get; set; }

        /// <summary>Burn DetectCondition that is true when the prerequisite is already installed.</summary>
        [Parameter]
        public string DetectCondition { get; set; }

        /// <summary>URL Burn downloads the payload from when it is not embedded.</summary>
        [Parameter]
        public string DownloadUrl { get; set; }

        /// <summary>Install per-machine (default true). Most redists require this.</summary>
        [Parameter]
        public bool PerMachine { get; set; } = true;

        /// <summary>Embed the payload into the bundle (default true). Set false to download at runtime.</summary>
        [Parameter]
        public bool Compressed { get; set; } = true;

        /// <summary>Non-zero exit codes treated as success (default "3010" reboot-required).</summary>
        [Parameter]
        public string SuccessExitCodes { get; set; } = "3010";

        protected override void ProcessRecord()
        {
            SourceFile = GetUnresolvedProviderPathFromPSPath(SourceFile);

            WriteObject(new Models.BundlePackage
            {
                Name = Name,
                SourceFile = SourceFile,
                PackageType = PackageType,
                InstallCommand = InstallCommand,
                RepairCommand = RepairCommand,
                UninstallCommand = UninstallCommand,
                DetectCondition = DetectCondition,
                DownloadUrl = DownloadUrl,
                PerMachine = PerMachine,
                Compressed = Compressed,
                SuccessExitCodes = SuccessExitCodes
            });
        }
    }
}
