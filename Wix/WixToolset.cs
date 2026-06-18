using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace PSMSI.Wix
{
    /// <summary>
    /// Pins and reports the bundled WiX Toolset version (issue #10).
    ///
    /// PSMSI ships the WiX v3 toolset (candle/light/dark/insignia/burn) inside <c>Wix\bin</c>.
    /// This class records the exact version PSMSI is built and tested against so the build is
    /// reproducible and any drift in the bundled binaries is detectable. See docs/WIX-VERSION.md
    /// for the upgrade policy and docs/WIX-MIGRATION.md for the path to WiX v4/v5.
    /// </summary>
    public static class WixToolset
    {
        /// <summary>The WiX v3 toolset version PSMSI is pinned to.</summary>
        public const string PinnedVersion = "3.11.1.2318";

        /// <summary>Returns the absolute path to the bundled <c>Wix\bin</c> directory.</summary>
        public static string BinDirectory
        {
            get
            {
                var assemblyBasePath = Path.GetDirectoryName(typeof(WixToolset).GetTypeInfo().Assembly.Location);
                return Path.Combine(assemblyBasePath, "wix", "bin");
            }
        }

        /// <summary>Returns the full path to a tool in the bundled WiX bin directory.</summary>
        public static string ToolPath(string toolFileName) => Path.Combine(BinDirectory, toolFileName);

        /// <summary>Reads the FileVersion of the bundled candle.exe, or null if it cannot be read.</summary>
        public static string GetBundledVersion()
        {
            try
            {
                var candle = ToolPath("candle.exe");
                if (!File.Exists(candle)) return null;
                return FileVersionInfo.GetVersionInfo(candle).FileVersion;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Returns true when the bundled toolset matches <see cref="PinnedVersion"/>.
        /// <paramref name="actualVersion"/> receives the detected version (may be null).
        /// </summary>
        public static bool VerifyPinnedVersion(out string actualVersion)
        {
            actualVersion = GetBundledVersion();
            return actualVersion != null &&
                   string.Equals(actualVersion, PinnedVersion, StringComparison.OrdinalIgnoreCase);
        }
    }
}
