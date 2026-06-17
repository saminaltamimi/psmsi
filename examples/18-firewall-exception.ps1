# Example: Windows Firewall rule (issue #4)
# Opens a firewall rule on install and removes it on uninstall, via the WiX Firewall extension.
# Scope the rule by PORT (with protocol) or by PROGRAM. Place inside a Content block.
# Note: the pinned WiX v3 firewall extension authors INBOUND rules only (outbound needs WiX v4).

New-Installer -ProductName "My App" -UpgradeCode '4d6e1f08-2a39-4b57-8c14-9e0a5d7b62f1' -RequiresElevation -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder" -Content {
        New-InstallerDirectory -DirectoryName "My App" -Content {
            New-InstallerFile -Source (Join-Path $PSScriptRoot 'MyService.exe') -Id 'svc'

            # Open an inbound TCP port.
            New-InstallerFirewallException -Name 'My App HTTPS' -Port '8443' -Protocol tcp -Scope any -Profile all

            # Or allow a specific program (any port) on the private/domain profiles.
            New-InstallerFirewallException -Name 'My App Service' -Program (Join-Path $PSScriptRoot 'MyService.exe') -Profile domain
        }
    }
} -OutputDirectory (Join-Path $PSScriptRoot "output")
