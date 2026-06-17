using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace PSMSI.Wix
{
    /// <summary>
    /// Wraps the Windows SDK <c>signtool.exe</c> to apply an Authenticode signature to a
    /// produced artifact (MSI or Burn bundle EXE). Signing is the foundation for a
    /// STIG / WDAC / SmartScreen-friendly distribution: a correctly signed and timestamped
    /// package is trusted under code-integrity policies and avoids "Unknown Publisher" prompts.
    /// </summary>
    public class SignTool
    {
        /// <summary>
        /// Applies an Authenticode signature to <paramref name="options"/>.FilePath.
        /// The certificate is selected from a certificate store by SHA1 thumbprint (/sha1),
        /// which keeps private keys out of the build definition.
        /// </summary>
        public ToolResult Run(SignToolOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrEmpty(options.FilePath))
            {
                throw new ArgumentException("A file to sign must be specified.", nameof(options));
            }
            if (!File.Exists(options.FilePath))
            {
                throw new FileNotFoundException($"File to sign does not exist: {options.FilePath}");
            }

            var signtoolexe = ResolveSignToolPath(options.SignToolPath);
            if (signtoolexe == null)
            {
                return new ToolResult
                {
                    Success = false,
                    Error = "Unable to locate signtool.exe. Install the Windows SDK (Windows 10/11 Kit) " +
                            "or pass an explicit path via -SignToolPath."
                };
            }

            var process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = signtoolexe,
                Arguments = BuildArguments(options),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            process.Start();

            var toolResult = new ToolResult();
            toolResult.Output = process.StandardOutput.ReadToEnd();
            toolResult.Error = process.StandardError.ReadToEnd();

            process.WaitForExit();

            toolResult.Success = process.ExitCode == 0;
            return toolResult;
        }

        /// <summary>
        /// Builds the signtool argument string. Uses a dual-digest, RFC3161-timestamped
        /// signature when a timestamp URL is supplied so the signature remains valid after the
        /// signing certificate expires.
        /// </summary>
        internal static string BuildArguments(SignToolOptions options)
        {
            var algorithm = string.IsNullOrEmpty(options.DigestAlgorithm) ? "sha256" : options.DigestAlgorithm;
            var thumbprint = (options.CertificateThumbprint ?? string.Empty).Replace(" ", string.Empty);

            var sb = new StringBuilder();
            sb.Append("sign");
            sb.Append($" /fd {algorithm}");
            sb.Append($" /sha1 {thumbprint}");

            if (!string.IsNullOrEmpty(options.TimestampUrl))
            {
                // /tr = RFC3161 timestamp server, /td = timestamp digest algorithm.
                sb.Append($" /tr \"{options.TimestampUrl}\" /td {algorithm}");
            }

            if (options.Verbose)
            {
                sb.Append(" /v");
            }

            sb.Append($" \"{options.FilePath}\"");
            return sb.ToString();
        }

        /// <summary>
        /// Resolves the path to signtool.exe. Order of preference:
        /// 1. Explicit path supplied by the caller.
        /// 2. signtool.exe already on PATH.
        /// 3. The newest Windows 10/11 SDK build under the Windows Kits bin directory,
        ///    preferring the x64 then x86 then arm64 tool.
        /// Returns null when nothing can be found.
        /// </summary>
        public static string ResolveSignToolPath(string explicitPath)
        {
            if (!string.IsNullOrEmpty(explicitPath))
            {
                if (File.Exists(explicitPath)) return explicitPath;
                throw new FileNotFoundException($"signtool.exe not found at the supplied path: {explicitPath}");
            }

            var onPath = FindOnPath("signtool.exe");
            if (onPath != null) return onPath;

            return FindInWindowsKits();
        }

        private static string FindOnPath(string fileName)
        {
            var pathVar = Environment.GetEnvironmentVariable("PATH");
            if (string.IsNullOrEmpty(pathVar)) return null;

            foreach (var dir in pathVar.Split(Path.PathSeparator))
            {
                if (string.IsNullOrWhiteSpace(dir)) continue;
                string candidate;
                try { candidate = Path.Combine(dir.Trim(), fileName); }
                catch { continue; }
                if (File.Exists(candidate)) return candidate;
            }
            return null;
        }

        private static string FindInWindowsKits()
        {
            var roots = new List<string>();
            foreach (var pf in new[]
            {
                Environment.GetEnvironmentVariable("ProgramFiles(x86)"),
                Environment.GetEnvironmentVariable("ProgramFiles")
            })
            {
                if (string.IsNullOrEmpty(pf)) continue;
                roots.Add(Path.Combine(pf, "Windows Kits", "10", "bin"));
                roots.Add(Path.Combine(pf, "Windows Kits", "8.1", "bin"));
            }

            // Architecture preference: native build host first, then common fallbacks.
            var archPreference = new[] { "x64", "x86", "arm64" };

            var candidates = new List<string>();
            foreach (var root in roots)
            {
                if (!System.IO.Directory.Exists(root)) continue;

                // Versioned layout: <root>\10.0.22621.0\<arch>\signtool.exe
                foreach (var versionDir in SafeEnumerateDirectories(root))
                {
                    foreach (var arch in archPreference)
                    {
                        var candidate = Path.Combine(versionDir, arch, "signtool.exe");
                        if (File.Exists(candidate)) candidates.Add(candidate);
                    }
                }

                // Flat layout (older SDKs): <root>\<arch>\signtool.exe
                foreach (var arch in archPreference)
                {
                    var candidate = Path.Combine(root, arch, "signtool.exe");
                    if (File.Exists(candidate)) candidates.Add(candidate);
                }
            }

            // Prefer the highest SDK version (directory names sort by version string descending).
            return candidates
                .OrderByDescending(c => c, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();
        }

        private static IEnumerable<string> SafeEnumerateDirectories(string path)
        {
            try { return System.IO.Directory.GetDirectories(path); }
            catch { return Enumerable.Empty<string>(); }
        }
    }

    public class SignToolOptions
    {
        /// <summary>Absolute path of the artifact to sign (MSI or bundle EXE).</summary>
        public string FilePath { get; set; }

        /// <summary>SHA1 thumbprint of the signing certificate in a Windows certificate store.</summary>
        public string CertificateThumbprint { get; set; }

        /// <summary>RFC3161 timestamp server URL. When set, the signature is timestamped.</summary>
        public string TimestampUrl { get; set; }

        /// <summary>File / timestamp digest algorithm. Defaults to sha256.</summary>
        public string DigestAlgorithm { get; set; } = "sha256";

        /// <summary>Optional explicit path to signtool.exe. Auto-discovered when null.</summary>
        public string SignToolPath { get; set; }

        /// <summary>Emit verbose signtool output.</summary>
        public bool Verbose { get; set; }
    }
}
