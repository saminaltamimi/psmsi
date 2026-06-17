# Example: Authenticode-signed installer (issue #8)
# Produces an MSI that is signed and RFC3161-timestamped so it is trusted under
# STIG / WDAC code-integrity policy and avoids SmartScreen "Unknown Publisher" prompts.
#
# Replace the thumbprint with your code-signing certificate's SHA1 thumbprint
# (Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Select-Object Subject, Thumbprint).
# Signing uses the Windows signing API directly - no Windows SDK / signtool.exe required.

New-Installer -ProductName "My Signed Product" -UpgradeCode '1a73a1be-50e6-4e92-af03-586f4a9d9e82' -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder" -Content {
        New-InstallerDirectory -DirectoryName "My Signed Product" -Content {
            New-InstallerFile -Source (Join-Path $PSScriptRoot 'myCustomAction.ps1')
        }
    }
} -OutputDirectory (Join-Path $PSScriptRoot "output") -RequiresElevation `
  -CertificateThumbprint 'REPLACE_WITH_CERT_THUMBPRINT' `
  -TimestampUrl 'http://timestamp.digicert.com' `
  -FileDigestAlgorithm sha256 `
  -Verbose

# The embedded cabinet is covered by the MSI signature; no separate CAB signing pass is needed.
