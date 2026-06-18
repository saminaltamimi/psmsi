# Example: launch conditions (issue #5)
# Launch conditions are checked BEFORE any change is made, so an unsupported environment
# fails fast with a clear message instead of partway through the install.
# Pass condition(s) to -LaunchCondition (not the Content block).

$conditions = @(
    # Require Windows 8.1 / Server 2012 R2 or later (VersionNT 603).
    New-InstallerCondition 'VersionNT >= 603' 'This product requires Windows 8.1 / Server 2012 R2 or later.'
    # Require a 64-bit OS.
    New-InstallerCondition 'VersionNT64' 'This product requires a 64-bit version of Windows.'
    # Require PowerShell to be present (POWERSHELL is discovered by New-Installer's registry search).
    New-InstallerCondition 'POWERSHELL' 'Windows PowerShell is required but was not found.'
)

New-Installer -ProductName "My App" -UpgradeCode '4d6e1f08-2a39-4b57-8c14-9e0a5d7b62f1' -RequiresElevation `
    -LaunchCondition $conditions -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder" -Content {
        New-InstallerDirectory -DirectoryName "My App" -Content {
            New-InstallerFile -Source (Join-Path $PSScriptRoot 'myCustomAction.ps1')
        }
    }
} -OutputDirectory (Join-Path $PSScriptRoot "output")
