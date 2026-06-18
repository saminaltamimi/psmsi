using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace PSMSI.Wix
{
    public class Light
    {
        public ToolResult Run(LightOptions options)
        {
            var lightexe = WixToolset.ToolPath("light.exe");

            if (!File.Exists(lightexe))
            {
                throw new System.Exception($"File does not exist: {lightexe}");
            }

            var outputFileName = Path.Combine(options.OutputDirectory, options.MsiFileName);

            // Default extension preserves prior behaviour; callers (e.g. Burn bundles) can add more.
            var extensions = new List<string> { "WixUIExtension" };
            if (options.Extensions != null) extensions.AddRange(options.Extensions);
            var extArgs = string.Join(" ", extensions.ConvertAll(e => $"-ext {e}"));

            var light = new Process();
            light.StartInfo = new ProcessStartInfo();
            light.StartInfo.FileName = lightexe;
            light.StartInfo.Arguments = $"-v -sw1076 -spdb {extArgs} -out \"{outputFileName}\" \"{options.WixObjFile}\" -b \"{options.OutputDirectory.TrimEnd('\\')}\" -sice:ICE91 -sice:ICE69 -sice:ICE38 -sice:ICE57 -sice:ICE64 -sice:ICE204 -sice:ICE80";
            light.StartInfo.RedirectStandardOutput = true;
            light.StartInfo.RedirectStandardError = true;
            light.StartInfo.UseShellExecute = false;
            light.Start();

            var toolResult = new ToolResult();

            toolResult.Output = light.StandardOutput.ReadToEnd();
            toolResult.Error = light.StandardError.ReadToEnd();

            light.WaitForExit();

            toolResult.Success = File.Exists(Path.Combine(options.OutputDirectory, outputFileName));

            return toolResult;
        }
    }

    public class LightOptions
    {
        public string WixObjFile { get; set; }
        public string OutputDirectory { get; set; }
        public string MsiFileName { get; set; }
        /// <summary>Additional WiX extensions to load (e.g. "WixBalExtension" for Burn bundles).</summary>
        public List<string> Extensions { get; set; }
    }
}
