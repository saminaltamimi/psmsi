# Example: registry keys/values via the MSI component model (issue #1)
# Registry writes participate in install/repair/rollback/uninstall transactionally -
# no custom action required. Place New-InstallerRegistryKey inside a Content block.

New-Installer -ProductName "My App" -Manufacturer "Acme" -UpgradeCode '1a73a1be-50e6-4e92-af03-586f4a9d9e82' -RequiresElevation -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder" -Content {
        New-InstallerDirectory -DirectoryName "My App" -Content {
            New-InstallerFile -Source (Join-Path $PSScriptRoot 'myCustomAction.ps1')

            # A string value under HKLM (per-machine).
            New-InstallerRegistryKey -Root HKLM -Key 'Software\Acme\My App' -Name 'Version' -Value '1.0.0' -Type string

            # An integer value.
            New-InstallerRegistryKey -Root HKLM -Key 'Software\Acme\My App' -Name 'Installed' -Value '1' -Type integer

            # HKMU resolves to HKLM for a per-machine install or HKCU for a per-user install.
            New-InstallerRegistryKey -Root HKMU -Key 'Software\Acme\My App' -Name 'Scope' -Value 'auto' -Type string
        }
    }
} -OutputDirectory (Join-Path $PSScriptRoot "output")
