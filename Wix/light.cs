using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace PSMSI.Wix
{
    public class Light
    {
        public ToolResult Run(LightOptions options)
        {
            var assemblyBasePath = Path.GetDirectoryName(GetType().GetTypeInfo().Assembly.Location);
            var lightexe = Path.Combine(assemblyBasePath, "wix", "bin", "light.exe");

            if (!File.Exists(lightexe))
            {
                throw new System.Exception($"File does not exist: {lightexe}");
            }

            var outputFileName = Path.Combine(options.OutputDirectory, options.MsiFileName);

            // WixUIExtension is always loaded; callers can add more (e.g. WixFirewallExtension).
            var extensions = new List<string> { "WixUIExtension" };
            if (options.Extensions != null) extensions.AddRange(options.Extensions);
            var extArgs = string.Join(" ", extensions.ConvertAll(e => $"-ext {e}"));

            // ICE38/ICE57 (per-user keypath correctness) are deliberately NOT suppressed (issue #7)
            // so authoring errors surface at build time. The remaining suppressions are benign
            // WiX framework noise for this package shape.
            var light = new Process();
            light.StartInfo = new ProcessStartInfo();
            light.StartInfo.FileName = lightexe;
            light.StartInfo.Arguments = $"-v -sw1076 -spdb {extArgs} -out \"{outputFileName}\" \"{options.WixObjFile}\" -b \"{options.OutputDirectory.TrimEnd('\\')}\" -sice:ICE91 -sice:ICE69 -sice:ICE64 -sice:ICE204 -sice:ICE80";
            light.StartInfo.RedirectStandardOutput = true;
            light.StartInfo.RedirectStandardError = true;
            light.StartInfo.UseShellExecute = false;
            light.Start();

            var toolResult = new ToolResult();

            toolResult.Output = light.StandardOutput.ReadToEnd();
            toolResult.Error = light.StandardError.ReadToEnd();

            light.WaitForExit();

            // A validation (ICE) error makes light exit non-zero and skip emitting the MSI, so
            // require both a clean exit and the output file.
            toolResult.Success = light.ExitCode == 0 && File.Exists(Path.Combine(options.OutputDirectory, outputFileName));

            return toolResult;
        }
    }

    public class LightOptions
    {
        public string WixObjFile { get; set; }
        public string OutputDirectory { get; set; }
        public string MsiFileName { get; set; }

        /// <summary>Additional WiX extensions to load (e.g. "WixFirewallExtension").</summary>
        public List<string> Extensions { get; set; }
    }
}
