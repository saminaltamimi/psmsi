using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace PSMSI.Wix
{
    /// <summary>
    /// Wraps the WiX <c>torch.exe</c> to produce a Windows Installer transform (<c>.mst</c>) by
    /// diffing two MSIs (issue #11). Transforms are used to ship localized / customized variants of
    /// a base package without rebuilding it.
    /// </summary>
    public class Torch
    {
        public ToolResult Run(TorchOptions options)
        {
            var assemblyBasePath = Path.GetDirectoryName(GetType().GetTypeInfo().Assembly.Location);
            var torchexe = Path.Combine(assemblyBasePath, "wix", "bin", "torch.exe");

            if (!File.Exists(torchexe))
            {
                throw new System.Exception($"File does not exist: {torchexe}");
            }

            // -p preserves unchanged rows. With two MSI inputs and an .mst output, torch emits an
            // MSI transform that can be applied to the base package at install time.
            var process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = torchexe,
                Arguments = $"-p \"{options.BaseMsi}\" \"{options.TargetMsi}\" -out \"{options.OutputFile}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            process.Start();

            var toolResult = new ToolResult();
            toolResult.Output = process.StandardOutput.ReadToEnd();
            toolResult.Error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            toolResult.Success = process.ExitCode == 0 && File.Exists(options.OutputFile);
            return toolResult;
        }
    }

    public class TorchOptions
    {
        /// <summary>The baseline MSI.</summary>
        public string BaseMsi { get; set; }

        /// <summary>The modified MSI; differences from the baseline become the transform.</summary>
        public string TargetMsi { get; set; }

        /// <summary>Path of the .mst transform to produce.</summary>
        public string OutputFile { get; set; }
    }
}
