# Example: install and control a Windows service (issue #2)
# The service executable is installed, registered with the SCM, and started/stopped/removed
# transactionally during install/uninstall. Requires a per-machine install (-RequiresElevation).
# Point -Source at your real service .exe.

New-Installer -ProductName "My Service Product" -Manufacturer "Acme" -UpgradeCode '1a73a1be-50e6-4e92-af03-586f4a9d9e82' -RequiresElevation -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder" -Content {
        New-InstallerDirectory -DirectoryName "My Service Product" -Content {
            New-InstallerService -Name 'MyAppSvc' `
                -DisplayName 'My App Background Service' `
                -Description 'Runs background processing for My App.' `
                -Source (Join-Path $PSScriptRoot 'MyService.exe') `
                -Start auto `
                -Account 'LocalSystem' `
                -Dependencies 'Tcpip' `
                -ErrorControl normal
        }
    }
} -OutputDirectory (Join-Path $PSScriptRoot "output")

# -NoStartOnInstall installs the service stopped (start it later yourself).
# -Account 'NT AUTHORITY\NetworkService' (no password) for a lower-privilege account, or
# -Account 'DOMAIN\svc' -Password '...' for a named user.
