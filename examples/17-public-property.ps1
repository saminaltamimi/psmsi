# Example: public properties for silent / command-line installs (issue #6)
# Public properties are UPPERCASE and can be set on the msiexec command line, e.g.:
#   msiexec /i "My App.1.0.0.x86.msi" /qn INSTALLSCOPE=machine LICENSEKEY=ABC-123
# This is what MECM / Intune use for unattended deployment.
# Pass properties to -Property (not the Content block).

$properties = @(
    New-InstallerProperty -Name 'INSTALLSCOPE' -Value 'machine'   # default when not supplied
    New-InstallerProperty -Name 'LICENSEKEY' -Secure              # -Secure => SecureCustomProperties
)

New-Installer -ProductName "My App" -UpgradeCode '4d6e1f08-2a39-4b57-8c14-9e0a5d7b62f1' -RequiresElevation `
    -Property $properties -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder" -Content {
        New-InstallerDirectory -DirectoryName "My App" -Content {
            New-InstallerFile -Source (Join-Path $PSScriptRoot 'myCustomAction.ps1')
        }
    }
} -OutputDirectory (Join-Path $PSScriptRoot "output")

# Use -Secure for any property read during the elevated (deferred) part of the install so it
# crosses the privilege boundary on a per-machine silent install.
