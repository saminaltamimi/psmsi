using PSMSI.Models;
using PSMSI.Wix;
using PSMSI.Xml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Management.Automation;

namespace PSMSI
{
    /// <summary>
    /// Builds a WiX v3 Burn bundle (issue #10): a bootstrapper EXE that chains prerequisite
    /// redistributables (.NET runtime, VC++ redist, ...) ahead of the product MSI. Optionally
    /// dual-signs the bundle (engine + outer EXE) for STIG/WDAC validity.
    /// </summary>
    [Cmdlet(VerbsCommon.New, "InstallerBundle")]
    public class NewInstallerBundleCommand : PSCmdlet
    {
        [Parameter(Mandatory = true)]
        public string BundleName { get; set; }

        [Parameter]
        public Version Version { get; set; } = new Version(1, 0);

        [Parameter]
        public string Manufacturer { get; set; } = "Ironman Software, LLC";

        [Parameter(Mandatory = true)]
        public Guid UpgradeCode { get; set; }

        [Parameter(Mandatory = true)]
        public DirectoryInfo OutputDirectory { get; set; }

        /// <summary>Path to the product MSI produced by New-Installer. Appended last in the chain.</summary>
        [Parameter(Mandatory = true)]
        public string ProductMsi { get; set; }

        /// <summary>Ordered prerequisites from New-InstallerPrerequisite.</summary>
        [Parameter]
        public BundlePackage[] Chain { get; set; }

        [Parameter]
        public string AboutUrl { get; set; }

        [Parameter]
        public string HelpUrl { get; set; }

        [Parameter]
        public string LicenseFile { get; set; }

        // --- Authenticode signing (shared with issue #8) ---
        [Parameter]
        public string CertificateThumbprint { get; set; }

        [Parameter]
        public string TimestampUrl { get; set; } = "http://timestamp.digicert.com";

        [Parameter]
        public string SignToolPath { get; set; }

        [Parameter]
        [ValidateSet("sha1", "sha256", "sha384", "sha512")]
        public string FileDigestAlgorithm { get; set; } = "sha256";

        protected override void ProcessRecord()
        {
            ProductMsi = GetUnresolvedProviderPathFromPSPath(ProductMsi);
            if (!System.IO.File.Exists(ProductMsi))
            {
                throw new FileNotFoundException($"Product MSI not found: {ProductMsi}");
            }

            if (!OutputDirectory.Exists) OutputDirectory.Create();

            var bundle = new Bundle
            {
                Name = BundleName,
                Version = Version,
                Manufacturer = Manufacturer,
                UpgradeCode = UpgradeCode,
                OutputDirectory = OutputDirectory,
                ProductMsi = ProductMsi,
                Chain = Chain,
                AboutUrl = AboutUrl,
                HelpUrl = HelpUrl,
                LicenseFile = string.IsNullOrEmpty(LicenseFile) ? null : GetUnresolvedProviderPathFromPSPath(LicenseFile)
            };

            var baseName = $"{BundleName}.{Version}";
            var wxsFile = Path.Combine(OutputDirectory.FullName, $"{baseName}.bundle.wxs");
            var wxsObjFile = Path.Combine(OutputDirectory.FullName, $"{baseName}.bundle.wxsobj");
            var bundleExe = Path.Combine(OutputDirectory.FullName, $"{baseName}.exe");

            var generator = new BundleXmlGenerator();
            generator.Generate(bundle).Save(wxsFile);

            // Burn authoring needs the Bal (bootstrapper) and Util extensions.
            var candle = new Candle();
            var candleResult = candle.Run(new CandleOption
            {
                WxsFile = wxsFile,
                WxsObjFile = wxsObjFile,
                Extensions = new List<string> { "WixBalExtension.dll" }
            });
            if (!candleResult.Success)
            {
                throw new Exception(candleResult.Output + "\r\n" + candleResult.Error);
            }
            WriteVerbose(candleResult.Output);

            var light = new Light();
            var lightResult = light.Run(new LightOptions
            {
                MsiFileName = Path.GetFileName(bundleExe),
                OutputDirectory = OutputDirectory.FullName,
                WixObjFile = wxsObjFile,
                Extensions = new List<string> { "WixBalExtension" }
            });
            if (!lightResult.Success)
            {
                throw new Exception(lightResult.Output + "\r\n" + lightResult.Error);
            }
            WriteVerbose(lightResult.Output);

            if (!string.IsNullOrEmpty(CertificateThumbprint))
            {
                SignBundle(bundleExe);
            }

            WriteVerbose($"Bundle created: {bundleExe}");
        }

        /// <summary>
        /// Dual-signs a Burn bundle: detach engine (insignia -ib), sign the engine, reattach
        /// (insignia -ab), then sign the outer bundle. This is the signature layout WDAC and
        /// SmartScreen expect for Burn bootstrappers.
        /// </summary>
        private void SignBundle(string bundleExe)
        {
            var insignia = new Insignia();
            var signTool = new SignTool();
            var enginePath = Path.Combine(OutputDirectory.FullName, "burnengine.exe");

            var signOptions = new Func<string, SignToolOptions>(path => new SignToolOptions
            {
                FilePath = path,
                CertificateThumbprint = CertificateThumbprint,
                TimestampUrl = TimestampUrl,
                DigestAlgorithm = FileDigestAlgorithm,
                SignToolPath = SignToolPath,
                Verbose = true
            });

            var extract = insignia.ExtractEngine(bundleExe, enginePath);
            if (!extract.Success)
            {
                throw new Exception("insignia failed to extract the bundle engine.\r\n" + extract.Output + "\r\n" + extract.Error);
            }

            var signEngine = signTool.Run(signOptions(enginePath));
            if (!signEngine.Success)
            {
                throw new Exception("Signing the bundle engine failed.\r\n" + signEngine.Output + "\r\n" + signEngine.Error);
            }

            var reattach = insignia.ReattachEngine(enginePath, bundleExe, bundleExe);
            if (!reattach.Success)
            {
                throw new Exception("insignia failed to reattach the signed engine.\r\n" + reattach.Output + "\r\n" + reattach.Error);
            }

            var signBundle = signTool.Run(signOptions(bundleExe));
            if (!signBundle.Success)
            {
                throw new Exception("Signing the bundle failed.\r\n" + signBundle.Output + "\r\n" + signBundle.Error);
            }

            try { if (System.IO.File.Exists(enginePath)) System.IO.File.Delete(enginePath); } catch { /* best effort */ }

            WriteVerbose($"Dual-signed bundle (engine + outer EXE) with certificate {CertificateThumbprint}.");
        }
    }
}
