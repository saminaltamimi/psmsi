using System.Diagnostics;
using System.IO;

namespace PSMSI.Wix
{
    /// <summary>
    /// Wraps the bundled WiX <c>insignia.exe</c> to detach and reattach a Burn bundle's engine
    /// (issue #10). A Burn bundle EXE embeds a separate engine executable; for a STIG/WDAC-valid
    /// signature the engine must be signed on its own and reattached before the outer bundle is
    /// signed. Flow: ExtractEngine -> sign engine -> ReattachEngine -> sign bundle.
    /// </summary>
    public class Insignia
    {
        /// <summary>Detaches the bundle engine: <c>insignia -ib bundle.exe -o engine.exe</c>.</summary>
        public ToolResult ExtractEngine(string bundleExe, string engineExe)
        {
            return Run($"-ib \"{bundleExe}\" -o \"{engineExe}\"");
        }

        /// <summary>Reattaches the (signed) engine: <c>insignia -ab engine.exe bundle.exe -o bundle.exe</c>.</summary>
        public ToolResult ReattachEngine(string engineExe, string bundleExe, string outputBundleExe)
        {
            return Run($"-ab \"{engineExe}\" \"{bundleExe}\" -o \"{outputBundleExe}\"");
        }

        ToolResult Run(string arguments)
        {
            var insigniaexe = WixToolset.ToolPath("insignia.exe");
            if (!File.Exists(insigniaexe))
            {
                throw new System.Exception($"File does not exist: {insigniaexe}");
            }

            var process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = insigniaexe,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            process.Start();

            var result = new ToolResult();
            result.Output = process.StandardOutput.ReadToEnd();
            result.Error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            result.Success = process.ExitCode == 0;
            return result;
        }
    }
}
