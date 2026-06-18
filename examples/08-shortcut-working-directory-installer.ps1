# Example: Installer with Shortcut and Working Directory
# This script creates an MSI installer with a shortcut on the Desktop that sets the working directory.

# Create a sample image file for demonstration
$imagePath = Join-Path $PSScriptRoot 'services.png'
if (!(Test-Path $imagePath)) {
    # Create a blank PNG file (not a valid image, but placeholder for demo)
    Set-Content -Path $imagePath -Value $null
}

# Use a STATIC UpgradeCode (issue #7) - New-Guid each build breaks upgrades/patching/repair.
New-Installer -ProductName "MyImage" -UpgradeCode '8c4d2e07-9f13-4a26-b5e8-1d0a6f73c2bb' -Version 1.0.0 -Content {
    New-InstallerDirectory -PredefinedDirectoryName ProgramFilesFolder -Content {
        New-InstallerDirectory -DirectoryName 'MyDir' -Id 'MyDir' -Content {
            New-InstallerFile -Id 'Image' -Source $imagePath
        }
    }
    New-InstallerDirectory -PredefinedDirectoryName DesktopFolder -Content {
        New-InstallerShortcut -Name 'Test' -FileId 'Image' -WorkingDirectoryId 'MyDir'
    }    
} -OutputDirectory (Join-Path $PSScriptRoot "installer") -RequiresElevation
