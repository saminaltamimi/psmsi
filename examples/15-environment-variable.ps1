# Example: environment variables and PATH (issue #3)
# Changes are applied on install and reverted on uninstall through the MSI component model -
# no custom action required. Place New-InstallerEnvironmentVariable inside a Content block.

New-Installer -ProductName "My App" -Manufacturer "Acme" -UpgradeCode '1a73a1be-50e6-4e92-af03-586f4a9d9e82' -RequiresElevation -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder" -Content {
        New-InstallerDirectory -DirectoryName "My App" -Id 'INSTALLFOLDER' -Content {
            New-InstallerFile -Source (Join-Path $PSScriptRoot 'myCustomAction.ps1')

            # Append the install folder to the system PATH (removed on uninstall).
            New-InstallerEnvironmentVariable -Name 'PATH' -Value '[INSTALLFOLDER]' -Append -System

            # Set a plain machine-scoped variable.
            New-InstallerEnvironmentVariable -Name 'MYAPP_HOME' -Value '[INSTALLFOLDER]' -System

            # A per-user variable (default scope) that is left behind on uninstall.
            New-InstallerEnvironmentVariable -Name 'MYAPP_USER_FLAG' -Value '1' -Permanent
        }
    }
} -OutputDirectory (Join-Path $PSScriptRoot "output")

# -Prepend adds to the front of PATH instead of the end. -Action remove deletes a variable.
