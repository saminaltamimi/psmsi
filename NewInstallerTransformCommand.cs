using System;
using System.IO;
using System.Management.Automation;
using PSMSI.Wix;

namespace PSMSI
{
    /// <summary>
    /// Produces a Windows Installer transform (<c>.mst</c>) by diffing a base MSI against a modified
    /// one (issue #11). Use it to ship localized or customized variants of a package — build the
    /// base MSI, build a variant (e.g. different properties or language), then capture the
    /// difference as a transform that can be applied at install time
    /// (<c>msiexec /i base.msi TRANSFORMS=variant.mst</c>).
    /// </summary>
    [Cmdlet(VerbsCommon.New, "InstallerTransform")]
    [OutputType(typeof(FileInfo))]
    public class NewInstallerTransformCommand : PSCmdlet
    {
        [Parameter(Mandatory = true, Position = 0)]
        public string BaseMsi { get; set; }

        [Parameter(Mandatory = true, Position = 1)]
        public string TargetMsi { get; set; }

        [Parameter(Mandatory = true, Position = 2)]
        public string OutputFile { get; set; }

        protected override void ProcessRecord()
        {
            var baseMsi = base.GetUnresolvedProviderPathFromPSPath(BaseMsi);
            var targetMsi = base.GetUnresolvedProviderPathFromPSPath(TargetMsi);
            var output = base.GetUnresolvedProviderPathFromPSPath(OutputFile);

            if (!File.Exists(baseMsi)) throw new FileNotFoundException($"Base MSI not found: {baseMsi}");
            if (!File.Exists(targetMsi)) throw new FileNotFoundException($"Target MSI not found: {targetMsi}");

            var torch = new Torch();
            var result = torch.Run(new TorchOptions
            {
                BaseMsi = baseMsi,
                TargetMsi = targetMsi,
                OutputFile = output
            });

            if (!result.Success)
            {
                throw new Exception("Creating the transform failed.\r\n" + result.Output + "\r\n" + result.Error);
            }

            WriteVerbose(result.Output);
            WriteObject(new FileInfo(output));
        }
    }
}
