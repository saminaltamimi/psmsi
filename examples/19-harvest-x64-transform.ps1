# Example: recursive harvesting, 64-bit marking, and transforms (issue #11)

$payloadDir = Join-Path $PSScriptRoot 'payload'   # a folder full of files to install

# 1. Recursive harvesting: add every file (and sub-folder) under .\payload without listing them
#    by hand. -Platform x64 marks the components Win64="yes" and targets the 64-bit Program Files.
New-Installer -ProductName "My App" -UpgradeCode 'b7e94c21-8d36-4f50-a1c8-2e9f6047d3aa' -Version 1.0.0 -Platform x64 -RequiresElevation -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFiles64Folder" -Content {
        New-InstallerDirectory -DirectoryName "My App" -Content {
            New-InstallerFile -Source $payloadDir -Recurse
        }
    }
} -OutputDirectory (Join-Path $PSScriptRoot "output")

# 2. Transforms (.mst): build a second variant (e.g. a localized product name or different
#    default properties) using the SAME -ProductId, then capture the difference as a transform.
#    Apply it at install time with:  msiexec /i "My App.msi" TRANSFORMS=fr-FR.mst
$base    = Join-Path $PSScriptRoot 'output\My App.1.0.0.x64.msi'
$variant = Join-Path $PSScriptRoot 'output-fr\My App.1.0.0.x64.msi'
# (build $variant the same way with -ProductId matching the base, then:)
# New-InstallerTransform -BaseMsi $base -TargetMsi $variant -OutputFile (Join-Path $PSScriptRoot 'fr-FR.mst')
