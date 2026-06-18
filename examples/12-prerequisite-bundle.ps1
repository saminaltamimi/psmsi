# Example: Burn bundle chaining a prerequisite ahead of the product MSI (issue #10)
# Builds the product MSI, then wraps it in a Burn bootstrapper EXE that installs a
# prerequisite redistributable first. See docs/BURN-BUNDLES.md for details.

$output = Join-Path $PSScriptRoot "output"

# 1. Build the product MSI.
New-Installer -ProductName "My App" -UpgradeCode '1a73a1be-50e6-4e92-af03-586f4a9d9e82' -Version 1.0.0 -RequiresElevation -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder" -Content {
        New-InstallerDirectory -DirectoryName "My App" -Content {
            New-InstallerFile -Source (Join-Path $PSScriptRoot 'myCustomAction.ps1')
        }
    }
} -OutputDirectory $output

$msi = Join-Path $output 'My App.1.0.0.x86.msi'

# 2. Describe the prerequisite(s). Point -SourceFile at the real redistributable you ship.
#    (Replace the path below with e.g. vc_redist.x64.exe or windowsdesktop-runtime.exe.)
$prereq = New-InstallerPrerequisite -Name "VCRedist" `
    -SourceFile (Join-Path $PSScriptRoot 'redist\vc_redist.x64.exe') `
    -InstallCommand "/install /quiet /norestart" `
    -SuccessExitCodes "3010"

# 3. Build the bundle EXE (prerequisite first, then the product MSI).
New-InstallerBundle -BundleName "My App Setup" -Version 1.0.0 `
    -UpgradeCode '2b84b2cf-61f7-4f03-bf14-697f5bae0f93' `
    -ProductMsi $msi `
    -Chain @($prereq) `
    -OutputDirectory $output `
    -Verbose

# Add -CertificateThumbprint '...' to dual-sign the bundle (engine + outer EXE).
