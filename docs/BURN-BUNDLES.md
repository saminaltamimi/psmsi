# Burn Bundles (Prerequisite Chaining)

`New-InstallerBundle` wraps your product MSI in a **Burn bootstrapper EXE** that installs
prerequisites — the .NET runtime, the Visual C++ redistributable, etc. — *before* your MSI, in a
single chained, transactional run. Built on the bundled WiX v3 Burn engine + `WixBalExtension`.

This is the recommended distribution format on locked-down (STIG/WDAC) hosts: a single signed EXE
that brings its own dependencies instead of relying on the target machine already having them.

## Cmdlets

* `New-InstallerPrerequisite` — describes one redistributable in the chain.
* `New-InstallerBundle` — builds the bundle EXE from a chain + your product MSI, and optionally
  dual-signs it.

## Example

```powershell
# 1. Build the product MSI as usual.
New-Installer -ProductName "My App" -UpgradeCode '...' -RequiresElevation -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder" -Content {
        New-InstallerDirectory -DirectoryName "My App" -Content {
            New-InstallerFile -Source .\MyApp.exe
        }
    }
} -OutputDirectory .\output

# 2. Describe the prerequisites (payloads you ship alongside the bundle).
$vcredist = New-InstallerPrerequisite -Name "VCRedist" `
    -SourceFile .\redist\vc_redist.x64.exe `
    -InstallCommand "/install /quiet /norestart" `
    -DetectCondition "VCRedistInstalled" `   # a Burn variable set by a RegistrySearch
    -SuccessExitCodes "3010"                 # 3010 = reboot required, treated as success

$dotnet = New-InstallerPrerequisite -Name "DotNetRuntime" `
    -SourceFile .\redist\windowsdesktop-runtime.exe `
    -InstallCommand "/install /quiet /norestart" `
    -SuccessExitCodes "3010"

# 3. Chain them ahead of the product MSI and build the bundle.
New-InstallerBundle -BundleName "My App Setup" -Version 1.0.0 `
    -UpgradeCode '2b84b2cf-61f7-4f03-bf14-697f5bae0f93' `
    -ProductMsi .\output\My App.1.0.0.x86.msi `
    -Chain @($vcredist, $dotnet) `
    -OutputDirectory .\output `
    -CertificateThumbprint 'AB12...'         # optional; dual-signs the bundle
```

## `New-InstallerPrerequisite` parameters

| Parameter | Purpose |
| --------- | ------- |
| `-Name` | Friendly name; also derives the package Id. |
| `-SourceFile` | Local path to the redistributable (`.exe` or `.msi`). |
| `-PackageType` | `exe` (default) or `msi`. |
| `-InstallCommand` | Silent install switches, e.g. `/install /quiet /norestart`. |
| `-RepairCommand` / `-UninstallCommand` | Optional silent repair/uninstall switches. |
| `-DetectCondition` | Burn condition that is true when the prereq is already present, so it is skipped. |
| `-DownloadUrl` | URL Burn downloads from when the payload is not embedded. |
| `-PerMachine` | Install per-machine (default `$true`). |
| `-Compressed` | Embed the payload into the bundle (default `$true`). Set `$false` to download at runtime. |
| `-SuccessExitCodes` | Non-zero exit codes treated as success (default `3010`, reboot-required). |

## Signing (STIG / WDAC / SmartScreen)

When `-CertificateThumbprint` is supplied, `New-InstallerBundle` performs the **dual-sign** flow
that Burn requires — signing the outer EXE alone is not sufficient, because a Burn bundle embeds a
separate engine executable that code-integrity policy validates independently:

1. `insignia -ib bundle.exe -o burnengine.exe` — detach the engine.
2. Authenticode-sign `burnengine.exe` (via the Windows signing API — no Windows SDK required).
3. `insignia -ab burnengine.exe bundle.exe -o bundle.exe` — reattach the signed engine.
4. Authenticode-sign the outer `bundle.exe`.

Sign your **product MSI** too (via `New-Installer -CertificateThumbprint`, see issue #8) so every
payload in the chain is individually trusted.

## Notes / current limitations

* The Burn engine used is the **bundled WiX v3** `burn.exe` (pinned, see [WIX-VERSION.md](WIX-VERSION.md)).
* `-DetectCondition` expects a Burn variable; defining the backing `RegistrySearch`/`util:` search
  is not yet surfaced as a parameter — author it in the MSI or extend the generator. This is the
  main remaining gap for fully unattended re-detection.
* End-to-end install was not exercised in CI (it requires real redistributable payloads and an
  elevated target). The build pipeline (candle + light → signed EXE) is exercised.
