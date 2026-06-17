using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace PSMSI.Wix
{
    /// <summary>
    /// Applies an Authenticode signature to a produced artifact (MSI or Burn bundle EXE)
    /// using the Windows signing API (<c>mssign32!SignerSignEx</c> + <c>SignerTimeStampEx2</c>)
    /// directly — the same code path PowerShell's <c>Set-AuthenticodeSignature</c> uses. This
    /// removes any dependency on the Windows SDK / <c>signtool.exe</c>, so signing works on a
    /// bare build agent. The certificate is selected from a certificate store by SHA1 thumbprint,
    /// keeping private keys out of the build definition. A correctly signed and RFC3161-timestamped
    /// package is trusted under STIG / WDAC code-integrity policies and avoids "Unknown Publisher"
    /// prompts.
    /// </summary>
    public class SignTool
    {
        // --- mssign32 signing API ---

        private const uint SIGNER_SUBJECT_FILE = 0x01;
        private const uint SIGNER_CERT_STORE = 0x02;
        private const uint SIGNER_CERT_POLICY_CHAIN = 0x02;
        private const uint SIGNER_NO_ATTR = 0x00;
        private const uint SIGNER_TIMESTAMP_RFC3161 = 0x02;

        // ALG_ID values (wincrypt.h)
        private const uint CALG_SHA1 = 0x00008004;
        private const uint CALG_SHA_256 = 0x0000800c;
        private const uint CALG_SHA_384 = 0x0000800d;
        private const uint CALG_SHA_512 = 0x0000800e;

        // RFC3161 timestamp digest OIDs (wincrypt.h)
        private const string OID_SHA1 = "1.3.14.3.2.26";
        private const string OID_SHA256 = "2.16.840.1.101.3.4.2.1";
        private const string OID_SHA384 = "2.16.840.1.101.3.4.2.2";
        private const string OID_SHA512 = "2.16.840.1.101.3.4.2.3";

        /// <summary>
        /// Signs <paramref name="options"/>.FilePath. The certificate is located by SHA1 thumbprint
        /// in the CurrentUser then LocalMachine "My" stores. When a timestamp URL is supplied the
        /// signature is RFC3161-timestamped so it survives certificate expiry. Returns a failed
        /// <see cref="ToolResult"/> (rather than throwing) so callers can decide how to surface it.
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

            X509Certificate2 cert;
            try
            {
                cert = FindCertificate(options.CertificateThumbprint);
            }
            catch (Exception ex)
            {
                return new ToolResult { Success = false, Error = ex.Message };
            }

            uint algId = MapAlgId(options.DigestAlgorithm);
            var thumb = cert.Thumbprint; // capture before the handle is released below

            try
            {
                Sign(options.FilePath, cert, algId, options.TimestampUrl);
            }
            catch (Exception ex)
            {
                return new ToolResult { Success = false, Error = ex.Message };
            }
            finally
            {
                cert.Reset();
            }

            var ts = string.IsNullOrEmpty(options.TimestampUrl) ? string.Empty : $", RFC3161-timestamped via {options.TimestampUrl}";
            return new ToolResult
            {
                Success = true,
                Output = $"Signed '{Path.GetFileName(options.FilePath)}' with certificate {thumb} " +
                         $"({MapAlgName(algId)}{ts})."
            };
        }

        /// <summary>
        /// Locates the signing certificate by SHA1 thumbprint, searching CurrentUser\My first,
        /// then LocalMachine\My. Throws when no certificate matches.
        /// </summary>
        private static X509Certificate2 FindCertificate(string thumbprint)
        {
            if (string.IsNullOrEmpty(thumbprint))
            {
                throw new ArgumentException("A certificate thumbprint must be supplied.");
            }

            var normalized = thumbprint.Replace(" ", string.Empty).Replace("​", string.Empty).ToUpperInvariant();

            foreach (var location in new[] { StoreLocation.CurrentUser, StoreLocation.LocalMachine })
            {
                var store = new X509Store(StoreName.My, location);
                try
                {
                    store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
                    foreach (var c in store.Certificates)
                    {
                        if (string.Equals(c.Thumbprint, normalized, StringComparison.OrdinalIgnoreCase))
                        {
                            return c;
                        }
                    }
                }
                catch (System.Security.Cryptography.CryptographicException)
                {
                    // Store not present at this location; try the next.
                }
                finally
                {
                    store.Close();
                }
            }

            throw new InvalidOperationException(
                $"No certificate with thumbprint '{normalized}' was found in the CurrentUser or LocalMachine 'My' store. " +
                "Import the code-signing certificate (with its private key) before signing.");
        }

        private static uint MapAlgId(string algorithm)
        {
            switch ((algorithm ?? "sha256").Trim().ToLowerInvariant())
            {
                case "sha1": return CALG_SHA1;
                case "sha384": return CALG_SHA_384;
                case "sha512": return CALG_SHA_512;
                case "sha256":
                default: return CALG_SHA_256;
            }
        }

        private static string MapAlgName(uint algId)
        {
            switch (algId)
            {
                case CALG_SHA1: return "sha1";
                case CALG_SHA_384: return "sha384";
                case CALG_SHA_512: return "sha512";
                default: return "sha256";
            }
        }

        private static string MapTimestampOid(uint algId)
        {
            switch (algId)
            {
                case CALG_SHA1: return OID_SHA1;
                case CALG_SHA_384: return OID_SHA384;
                case CALG_SHA_512: return OID_SHA512;
                default: return OID_SHA256;
            }
        }

        /// <summary>
        /// Signs (and, when a timestamp URL is supplied, RFC3161-timestamps) the file in a single
        /// SignerSignEx2 call. Throws on any non-zero HRESULT.
        /// </summary>
        private static void Sign(string filePath, X509Certificate2 cert, uint algId, string timestampUrl)
        {
            IntPtr pIndex = IntPtr.Zero;
            IntPtr pFileInfo = IntPtr.Zero;
            IntPtr pStoreInfo = IntPtr.Zero;
            IntPtr pSignerContext = IntPtr.Zero;

            try
            {
                // DWORD index = 0 (which subject in pSubjectInfo we are signing).
                pIndex = Marshal.AllocHGlobal(sizeof(uint));
                Marshal.WriteInt32(pIndex, 0);

                var fileInfo = new SIGNER_FILE_INFO
                {
                    cbSize = (uint)Marshal.SizeOf(typeof(SIGNER_FILE_INFO)),
                    pwszFileName = filePath,
                    hFile = IntPtr.Zero
                };
                pFileInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SIGNER_FILE_INFO)));
                Marshal.StructureToPtr(fileInfo, pFileInfo, false);

                var subjectInfo = new SIGNER_SUBJECT_INFO
                {
                    cbSize = (uint)Marshal.SizeOf(typeof(SIGNER_SUBJECT_INFO)),
                    pdwIndex = pIndex,
                    dwSubjectChoice = SIGNER_SUBJECT_FILE,
                    pSignerFileInfo = pFileInfo
                };

                var storeInfo = new SIGNER_CERT_STORE_INFO
                {
                    cbSize = (uint)Marshal.SizeOf(typeof(SIGNER_CERT_STORE_INFO)),
                    pSigningCert = cert.Handle, // PCCERT_CONTEXT
                    dwCertPolicy = SIGNER_CERT_POLICY_CHAIN,
                    hCertStore = IntPtr.Zero
                };
                pStoreInfo = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SIGNER_CERT_STORE_INFO)));
                Marshal.StructureToPtr(storeInfo, pStoreInfo, false);

                var signerCert = new SIGNER_CERT
                {
                    cbSize = (uint)Marshal.SizeOf(typeof(SIGNER_CERT)),
                    dwCertChoice = SIGNER_CERT_STORE,
                    pCertStoreInfo = pStoreInfo,
                    hwnd = IntPtr.Zero
                };

                var signatureInfo = new SIGNER_SIGNATURE_INFO
                {
                    cbSize = (uint)Marshal.SizeOf(typeof(SIGNER_SIGNATURE_INFO)),
                    algidHash = algId,
                    dwAttrChoice = SIGNER_NO_ATTR,
                    pAttrAuthcode = IntPtr.Zero,
                    psAuthenticated = IntPtr.Zero,
                    psUnauthenticated = IntPtr.Zero
                };

                bool timestamp = !string.IsNullOrEmpty(timestampUrl);
                uint tsFlags = timestamp ? SIGNER_TIMESTAMP_RFC3161 : 0;
                string tsOid = timestamp ? MapTimestampOid(algId) : null;
                string tsUrl = timestamp ? timestampUrl : null;

                int hr = SignerSignEx2(0, ref subjectInfo, ref signerCert, ref signatureInfo,
                                       IntPtr.Zero, tsFlags, tsOid, tsUrl, IntPtr.Zero, IntPtr.Zero,
                                       out pSignerContext, IntPtr.Zero, IntPtr.Zero);
                if (hr != 0)
                {
                    var what = timestamp
                        ? "SignerSignEx2 (sign + RFC3161 timestamp) failed"
                        : "SignerSignEx2 (sign) failed";
                    throw new InvalidOperationException(
                        $"{what} (HRESULT 0x{hr:X8}). " + DescribeHr(hr) +
                        (timestamp ? $" Timestamp server: {timestampUrl}." : string.Empty));
                }
            }
            finally
            {
                if (pSignerContext != IntPtr.Zero) SignerFreeSignerContext(pSignerContext);
                if (pStoreInfo != IntPtr.Zero) Marshal.FreeHGlobal(pStoreInfo);
                if (pFileInfo != IntPtr.Zero) Marshal.FreeHGlobal(pFileInfo);
                if (pIndex != IntPtr.Zero) Marshal.FreeHGlobal(pIndex);
            }
        }

        private static string DescribeHr(int hr)
        {
            // Common signing HRESULTs worth a friendlier hint.
            switch (unchecked((uint)hr))
            {
                case 0x80092004: return "The certificate or its private key could not be found / accessed (CRYPT_E_NOT_FOUND).";
                case 0x8009200E: return "No signing certificate context was supplied (CRYPT_E_NO_SIGNER).";
                case 0x80070002: return "The file or timestamp endpoint could not be found (ERROR_FILE_NOT_FOUND).";
                default:
                    return new System.ComponentModel.Win32Exception(hr).Message;
            }
        }

        [DllImport("mssign32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        private static extern int SignerSignEx2(
            uint dwFlags,
            ref SIGNER_SUBJECT_INFO pSubjectInfo,
            ref SIGNER_CERT pSignerCert,
            ref SIGNER_SIGNATURE_INFO pSignatureInfo,
            IntPtr pProviderInfo,
            uint dwTimestampFlags,
            [MarshalAs(UnmanagedType.LPStr)] string pszTimestampAlgorithmOid,
            [MarshalAs(UnmanagedType.LPWStr)] string pwszHttpTimeStamp,
            IntPtr psRequest,
            IntPtr pSipData,
            out IntPtr ppSignerContext,
            IntPtr pCryptoPolicy,
            IntPtr pReserved);

        [DllImport("mssign32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern int SignerFreeSignerContext(IntPtr pSignerContext);

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_SUBJECT_INFO
        {
            public uint cbSize;
            public IntPtr pdwIndex;
            public uint dwSubjectChoice;
            public IntPtr pSignerFileInfo; // union; only the file choice is used here
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SIGNER_FILE_INFO
        {
            public uint cbSize;
            [MarshalAs(UnmanagedType.LPWStr)] public string pwszFileName;
            public IntPtr hFile;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_CERT
        {
            public uint cbSize;
            public uint dwCertChoice;
            public IntPtr pCertStoreInfo; // union; only the store choice is used here
            public IntPtr hwnd;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_CERT_STORE_INFO
        {
            public uint cbSize;
            public IntPtr pSigningCert;
            public uint dwCertPolicy;
            public IntPtr hCertStore;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_SIGNATURE_INFO
        {
            public uint cbSize;
            public uint algidHash;
            public uint dwAttrChoice;
            public IntPtr pAttrAuthcode; // union
            public IntPtr psAuthenticated;
            public IntPtr psUnauthenticated;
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

        /// <summary>Emit verbose signing output.</summary>
        public bool Verbose { get; set; }
    }
}
