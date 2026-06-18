# Example: Installer with Shortcut
# This script creates an MSI installer with a shortcut on the Desktop to a file.

# Create a sample file for shortcut
$testFilePath = Join-Path $PSScriptRoot 'MyTextFile.txt'
if (!(Test-Path $testFilePath)) {
    Set-Content -Path $testFilePath -Value "This is a test file for shortcut."
}

# The UpgradeCode must be a STATIC GUID that never changes between versions (issue #7);
# generating a new one each build (e.g. New-Guid) breaks upgrades, patching and repair.
New-Installer -ProductName "My First Product" -UpgradeCode '3f2b1c84-6a55-4d9e-9b21-7c0e5a8d41aa' -Version 1.0.0 -Content {
    New-InstallerFile -Source $testFilePath -Id "myTestFile"
    New-InstallerDirectory -PredefinedDirectory "DesktopFolder" -Content {
        New-InstallerShortcut -Name "My Test File" -FileId "myTestFile"
    }
} -OutputDirectory (Join-Path $PSScriptRoot "output")
