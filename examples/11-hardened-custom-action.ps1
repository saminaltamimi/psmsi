# Example: Hardened, transactional custom action (issue #9)
# Demonstrates a STIG/WDAC-friendly custom action:
#  - runs deferred in the SYSTEM context for a per-machine install (-RequiresElevation)
#  - honours code-signing policy via -ExecutionPolicy AllSigned (NOT Bypass)
#  - pairs an install script with a rollback script so a failed install is reverted
#  - enables verbose MSI logging (/l*v equivalent) via -MsiLogging

$install  = Join-Path $PSScriptRoot 'install-action.ps1'
$rollback = Join-Path $PSScriptRoot 'rollback-action.ps1'
if (!(Test-Path $install))  { Set-Content $install  "Write-Host 'Configuring application...'" }
if (!(Test-Path $rollback)) { Set-Content $rollback "Write-Host 'Reverting configuration...'" }

New-Installer -ProductName "My Hardened Product" -UpgradeCode '1a73a1be-50e6-4e92-af03-586f4a9d9e82' -RequiresElevation -MsiLogging -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder" -Content {
        New-InstallerDirectory -DirectoryName "My Hardened Product" -Content {
            New-InstallerFile -Source $install  -Id 'InstallAction'
            New-InstallerFile -Source $rollback -Id 'RollbackAction'
        }
    }
} -CustomAction @(
    New-InstallerCustomAction -FileId 'InstallAction' -RunOnInstall `
        -ExecutionPolicy AllSigned `
        -RollbackFileId 'RollbackAction' `
        -CheckReturnValue
) -OutputDirectory (Join-Path $PSScriptRoot "output") -Verbose

# Sign both action scripts (and the MSI, see example 10) so AllSigned passes on the target.
