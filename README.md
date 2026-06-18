# Installers

PSMSI includes cmdlets for creating MSI packages that can contain any file and directory structure you wish. It also includes functionality to customize the installer interface by including custom EULAs and images.

## Getting Started

To get started creating installers with PSMSI, you will need to download the latest version of the PSMSI module. This can be installed with `Install-Module`.

```powershell
Install-Module PSMSI
```

## WiX Toolset

This module is based on v3 of the [Wix Toolset](https://wixtoolset.org/docs/v3/). There is so much more we could accomplish with this module. It mainly creates WiX XML and runs the WiX tools to generate MSIs. We're very open to PRs and issues. Feel free to check out the WiX documentation for features that could be added. 

The bundled toolset is **pinned to WiX v3.11.1.2318** for reproducibility; `New-Installer` warns if the bundled binaries drift from the pin. See [docs/WIX-VERSION.md](docs/WIX-VERSION.md) for the upgrade policy and [docs/WIX-MIGRATION.md](docs/WIX-MIGRATION.md) for the path to WiX v4/v5.

## Creating your first installer

The `New-Installer` cmdlet is used to generate an installer. It can contain directories and files for installation. The first step is to define the basic parameters of your installer.

The Product and UpgradeCode parameters are required. The UpgradeCode is a GUID that needs to remain the same for each version of your product and should be unique from other products.

```powershell
New-Installer -ProductName "My First Product" -UpgradeCode '1a73a1be-50e6-4e92-af03-586f4a9d9e82'
```

Within the Content parameter of the New-Installer cmdlet, you need to include a root directory for installation on the end user's machine. The root directory needs to be a predefined directory. One of the parameter sets on New-InstallerDirectory defines a PredefinedDirectory parameter that you can use to select the target root directory.

```powershell
New-InstallerDirectory -PredefinedDirectory "LocalAppDataFolder"
```

You can now optionally specify a nested directory within your root directory. This will be created if it does not exist and removed on uninstall.

```powershell
New-InstallerDirectory -DirectoryName "My First Product"
```

Finally, you can include files within your directory. The New-InstallerFile cmdlet accepts a Source parameter with the path to the file you would like to install.

```powershell
New-InstallerFile -Source .\MyTextFile.txt
```

The full script for this installer looks like this.

```powershell
New-Installer -ProductName "My First Product" -UpgradeCode '1a73a1be-50e6-4e92-af03-586f4a9d9e82' -Content {
    New-InstallerDirectory -PredefinedDirectory "LocalAppDataFolder"  -Content {
       New-InstallerDirectory -DirectoryName "My First Product" -Content {
          New-InstallerFile -Source .\license.txt
       }
    }
 } -OutputDirectory (Join-Path $PSScriptRoot "output")
```

Running the above script will produce a WXS, WXSOBJ and MSI file in the output directory. The MSI is the only file that you need to provide to your end users. The WXS and WXSOBJ files are artifacts of the Windows Installer XML Toolkit used to generate these installers.

## Installers

### All Users Installation

You can use the `-RequiresElevation` parameter of `New-Installer` to change from the default `PerUser` installation to a `PerMachine` installation.

The following creates an installer that will install to the program files folder.&#x20;

```powershell
New-Installer -ProductName "My First Product" -UpgradeCode '1a73a1be-50e6-4e92-af03-586f4a9d9e82' -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder"  -Content {
       New-InstallerDirectory -DirectoryName "My First Product" -Content {
          New-InstallerFile -Source .\license.txt
       }
    }
 } -OutputDirectory (Join-Path $PSScriptRoot "output") -RequiresElevation
```

### Add\Remove Programs Icon

The Application Icon that will be displayed within Add\Remove Programs can be defined using the `AddRemoveProgramsIcon` of `New-Installer`.&#x20;

```powershell
New-Installer -Product "My First Product" -UpgradeCode '1a73a1be-50e6-4e92-af03-586f4a9d9e82' -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder"  -Content {
       New-InstallerDirectory -DirectoryName "My First Product" -Content {
          New-InstallerFile -Source .\license.txt
       }
    }
 } -OutputDirectory (Join-Path $PSScriptRoot "output") -AddRemoveProgramsIcon "icon.ico"
```

### Upgrade Code

The `UpgradeCode` value should be static to ensure that upgrades work successfully. Define the upgrade code by on `New-Installer`.

```powershell
New-Installer -ProductName "My First Product" -UpgradeCode '1a73a1be-50e6-4e92-af03-586f4a9d9e82' -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder"  -Content {
       New-InstallerDirectory -DirectoryName "My First Product" -Content {
          New-InstallerFile -Source .\license.txt
       }
    }
 } -OutputDirectory (Join-Path $PSScriptRoot "output") 
```

### Version

The installer version is set using the `Version` parameter of `New-Installer`. You can provide upgrades by increasing the version and keeping the Upgrade Code the same.&#x20;

The version defaults to 1.0.&#x20;

```powershell
New-Installer -ProductName "My First Product" -UpgradeCode '1a73a1be-50e6-4e92-af03-586f4a9d9e82' -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFilesFolder"  -Content {
       New-InstallerDirectory -DirectoryName "My First Product" -Content {
          New-InstallerFile -Source .\license.txt
       }
    }
 } -OutputDirectory (Join-Path $PSScriptRoot "output") -Version 2.0
```

## Custom Actions

Custom actions allow you to run PowerShell scripts during install and uninstall. You will need to include the script as a file in your installer. Use the `FileId` parameter of `New-InstallerCustomAction` to reference the PS1 file you wish to execute.&#x20;

For example, you may have a script named `MyCustomAction.ps1` with an ID of `CustomAction`.&#x20;

```powershell
New-InstallerFile -Source .\myCustomAction.ps1 -Id 'CustomAction'
```

You can then use that script as a custom action during an installation.&#x20;

```powershell
New-InstallerCustomAction -FileId 'CustomAction' -RunOnInstall
```
Note that custom actions must be passed to `New-Installer` as an array in the `CustomAction` parameter (and **not** in the `Content` block).

### Arguments

You can pass arguments to both PowerShell.exe and your script. The `Arguments` parameter passes custom arguments to PowerShell.exe (like -NoProfile). The `ScriptArguments` parameter defines arguments to pass to the script itself.&#x20;

### CheckReturnValue

This checks the exit code of PowerShell.exe. If the exit code is non-zero, then it will cause the install to fail.&#x20;

### RunOnInstall

Runs the custom action during install.&#x20;

### RunOnUninstall

Runs the custom action during uninstall.

### ExecutionPolicy, Rollback and Impersonation (hardened actions)

Custom actions run **deferred** so they execute inside the Windows Installer transaction. They no longer hardcode `-ExecutionPolicy Bypass`; the policy is configurable via `-ExecutionPolicy` and defaults to `RemoteSigned` so signed-script policy is honoured under WDAC / Constrained Language Mode. Sign your action scripts and keep this restrictive.

* `-ExecutionPolicy` — PowerShell execution policy for the action (default `RemoteSigned`). Using `Bypass` emits a warning.
* `-RollbackFileId` / `-RollbackScriptArguments` — a paired rollback script, scheduled immediately before the deferred action, so a failed install is reverted transactionally.
* `-Impersonate` — force impersonation of the installing user. When omitted, per-machine (`-RequiresElevation`) installs run in the **system context** (`Impersonate="no"`, i.e. LocalSystem) and per-user installs impersonate the user.

`New-Installer -MsiLogging` sets the Windows Installer `MsiLogging` policy so a verbose log (equivalent to `msiexec /l*v`) is written automatically. See [examples/11-hardened-custom-action.ps1](examples/11-hardened-custom-action.ps1).

## Security & STIG Hardening

PSMSI can produce packages suited to locked-down (STIG / WDAC / SmartScreen) environments.

### Authenticode Signing

`New-Installer` (and `New-InstallerBundle`) accept `-CertificateThumbprint` to Authenticode-sign the produced artifact. Signing calls the Windows signing API (`mssign32`) directly — the same code path as `Set-AuthenticodeSignature` — so **no Windows SDK / `signtool.exe` is required**. The certificate is selected from the CurrentUser or LocalMachine `My` store by SHA1 thumbprint, a `sha256` signature is applied, and it is RFC3161-timestamped (`-TimestampUrl`, default DigiCert) so the signature survives certificate expiry. The embedded cabinet is covered by the MSI signature. See [examples/10-signed-installer.ps1](examples/10-signed-installer.ps1).

### Prerequisite Bundles

`New-InstallerBundle` + `New-InstallerPrerequisite` wrap your MSI in a Burn bootstrapper EXE that chains prerequisites (.NET runtime, VC++ redist, ...) ahead of the product, and can dual-sign the bundle (engine + outer EXE) as Burn requires. See [docs/BURN-BUNDLES.md](docs/BURN-BUNDLES.md) and [examples/12-prerequisite-bundle.ps1](examples/12-prerequisite-bundle.ps1).

## Directories and Files

You can create directories and files using `New-InstallerDirectory` and `New-InstallerFile`. Directories should start with one of the pre-defined directories provided by MSI.&#x20;

### Pre-defined Directories

Use the `PredefinedDirectory` parameter of `New-InstallerDirectory` to define the root folder for the installation. You can use directories such as `Program Files`, `AppData` and `CommonAppData`.&#x20;

### Custom Folders

Custom folders appear within pre-defined directories. You can nest folders to create a folder tree. Folders can then contain files. Use the `DirectoryName` parameter of `New-InstallerDirectory` to create a directory. Use `Content` to specify either folders or files to include.&#x20;

Including the `Configurable` property on `New-InstallerDirectory` will allow the end user to select a directory during installation.&#x20;

```powershell
New-InstallerDirectory -DirectoryName "My First Product" -Content {
    New-InstallerFile -Source .\license.txt
} -Configurable
```

### Files

Files are defined by their current location and an ID. The `Source` parameter should identify the file you wish to include. It's location in the `New-InstallerDirectory` tree will define where it is installed on disk.&#x20;

```powershell
New-InstallerDirectory -DirectoryName "My First Product" -Content {
    New-InstallerFile -Source .\license.txt
}
```

### Recursive Harvesting

Point `New-InstallerFile` at a directory with `-Recurse` to harvest every file (a component per file) and mirror the sub-directory structure, instead of enumerating large trees by hand. The harvested contents are added into the surrounding `Content` block.

```powershell
New-InstallerDirectory -DirectoryName "My App" -Content {
    New-InstallerFile -Source .\payload -Recurse
}
```

## 64-bit Installers

Pass `-Platform x64` (or `ia64`/`intel64`) to `New-Installer` to build a 64-bit package. Components are marked `Win64="yes"` so files land in the real 64-bit locations (e.g. `ProgramFiles64Folder`) instead of being redirected to the 32-bit view.

```powershell
New-Installer -ProductName "My App" -UpgradeCode '...' -Platform x64 -RequiresElevation -Content {
    New-InstallerDirectory -PredefinedDirectory "ProgramFiles64Folder" -Content {
        New-InstallerDirectory -DirectoryName "My App" -Content { New-InstallerFile -Source .\app.exe }
    }
} -OutputDirectory .\output
```

## Transforms (.mst)

Use `New-InstallerTransform` to capture the difference between two MSIs as a Windows Installer transform (`.mst`), for shipping localized or customized variants of a base package. Build the base and the variant with the **same** `-ProductId`, then diff them:

```powershell
New-InstallerTransform -BaseMsi .\output\App.msi -TargetMsi .\output-fr\App.msi -OutputFile .\fr-FR.mst
```

Apply the transform at install time:

```text
msiexec /i "App.msi" TRANSFORMS=fr-FR.mst
```

See [examples/19-harvest-x64-transform.ps1](examples/19-harvest-x64-transform.ps1).

## Testing

A Pester (v5) harness under `Tests/` validates that the module imports and that the core authoring paths (build, harvesting, 64-bit marking, transforms) produce real MSIs. Run it against a build with:

```powershell
$env:PSMSI_MODULE = ".\bin\Release\netstandard2.0\PSMSI.psd1"
Invoke-Pester -Path .\Tests
```

The `Test` GitHub Actions workflow runs this harness on every push and pull request.

## Shortcuts

Shortcuts can be defined for installers using `New-InstallerShortcut`. You will define where the shortcut is located using `New-InstallerDirectory` and reference a file by Id.&#x20;

For example, to define a file by ID, you would include the `Id` parameter of `New-InstallerFile`.&#x20;

```powershell
New-InstallerFile -Source .\MyTextFile.txt -Id "myTestFile"
```

Next, you would define the shortcut in a directory and reference the file by ID.

```powershell
New-InstallerDirectory -PredefinedDirectory "DesktopFolder" -Content {
    New-InstallerShortcut -Name "My Test File" -FileId "myTestFile"
}
```

### Working Directory

You can set the working directory of a shortcut by specifying the ID of the folder. The below example sets the working directory to the installation directory's ID.&#x20;

```powershell
New-Installer -ProductName "MyImage" -UpgradeCode '8c4d2e07-9f13-4a26-b5e8-1d0a6f73c2bb' -Version 1.0.0 -Content {
    New-InstallerDirectory -PredefinedDirectoryName ProgramFilesFolder -Content {
        New-InstallerDirectory -DirectoryName 'MyDir' -Id 'MyDir' -Content {
            New-InstallerFile -Id 'Image' -Source 'services.png'
        }
    }
    New-InstallerDirectory -PredefinedDirectoryName DesktopFolder -Content {
        New-InstallerShortcut -Name 'Test' -FileId 'Image' -WorkingDirectoryId 'MyDir'
    }    
} -OutputDirectory .\installer -RequiresElevation
```

## Registry Keys

Use `New-InstallerRegistryKey` to write registry keys and values. Because the write is part of the MSI component model it is installed, repaired and removed by Windows Installer — there is no need for a non-transactional custom action. Place it inside a `Content` block.

```powershell
New-InstallerDirectory -DirectoryName "My App" -Content {
    New-InstallerRegistryKey -Root HKLM -Key 'Software\Acme\My App' -Name 'Version' -Value '1.0.0' -Type string
}
```

`Root` accepts `HKLM`, `HKCU`, `HKMU` (per install scope), `HKCR` and `HKU`. `Type` accepts `string`, `integer`, `binary`, `expandable` and `multiString`. Omit `Name` to write the key's default value, and omit `Value` to create the key only. See [examples/13-registry-key.ps1](examples/13-registry-key.ps1).

## Windows Services

Use `New-InstallerService` to install and control a Windows service. The supplied executable is installed, registered with the SCM, and started/stopped/removed transactionally during install and uninstall. This requires a per-machine install (`-RequiresElevation`).

```powershell
New-InstallerDirectory -DirectoryName "My App" -Content {
    New-InstallerService -Name 'MyAppSvc' -DisplayName 'My App Service' `
        -Source .\MyService.exe -Start auto -Account 'LocalSystem'
}
```

`Start` accepts `auto`, `demand` or `disabled`. Use `-Account`/`-Password` to choose the run-as identity, `-Dependencies` to list prerequisite services, and `-NoStartOnInstall` to install the service without starting it. See [examples/14-windows-service.ps1](examples/14-windows-service.ps1).

## Environment Variables

Use `New-InstallerEnvironmentVariable` to set environment variables or modify `PATH`. The change is applied on install and reverted on uninstall through the MSI component model.

```powershell
New-InstallerDirectory -DirectoryName "My App" -Id 'INSTALLFOLDER' -Content {
    # Append the install folder to the system PATH.
    New-InstallerEnvironmentVariable -Name 'PATH' -Value '[INSTALLFOLDER]' -Append -System
    # Set a machine-scoped variable.
    New-InstallerEnvironmentVariable -Name 'MYAPP_HOME' -Value '[INSTALLFOLDER]' -System
}
```

Use `-Append`/`-Prepend` to add to the front or back of an existing value (such as `PATH`), `-System` for machine scope (default is the current user), `-Permanent` to leave the variable behind on uninstall, and `-Action remove` to delete a variable. See [examples/15-environment-variable.ps1](examples/15-environment-variable.ps1).

## Launch Conditions

Use `New-InstallerCondition` to block an install up front when the environment is unsupported, so it fails fast with a clear message instead of part way through the transaction. Pass the result(s) to the `-LaunchCondition` parameter of `New-Installer`. The expression must be **true** for the install to proceed.

```powershell
$conditions = @(
    New-InstallerCondition 'VersionNT >= 603' 'This product requires Windows 8.1 / Server 2012 R2 or later.'
    New-InstallerCondition 'VersionNT64' 'This product requires a 64-bit version of Windows.'
)

New-Installer -ProductName "My App" -UpgradeCode '4d6e1f08-2a39-4b57-8c14-9e0a5d7b62f1' -LaunchCondition $conditions -Content {
    # ...
} -OutputDirectory .\output
```

Common MSI properties for conditions: `VersionNT` (OS version ×100, e.g. `603` = 8.1, `1000` = 10/11), `VersionNT64` (set on 64-bit Windows), `Privileged`, and `Installed`. See [examples/16-launch-condition.ps1](examples/16-launch-condition.ps1).

## Public Properties (Silent Installs)

Use `New-InstallerProperty` to declare **public** properties (uppercase) that can be set on the msiexec command line for silent / MECM / Intune deployment. Pass them to the `-Property` parameter of `New-Installer`.

```powershell
$properties = @(
    New-InstallerProperty -Name 'INSTALLSCOPE' -Value 'machine'   # default when not supplied
    New-InstallerProperty -Name 'LICENSEKEY' -Secure
)

New-Installer -ProductName "My App" -UpgradeCode '4d6e1f08-2a39-4b57-8c14-9e0a5d7b62f1' -RequiresElevation -Property $properties -Content {
    # ...
} -OutputDirectory .\output
```

The package can then be installed unattended:

```text
msiexec /i "My App.1.0.0.x86.msi" /qn INSTALLSCOPE=machine LICENSEKEY=ABC-123
```

Use `-Secure` for any property read during the elevated (deferred) part of the install — it is added to `SecureCustomProperties` so it crosses the privilege boundary on a per-machine silent install. See [examples/17-public-property.ps1](examples/17-public-property.ps1).

## Firewall Rules

Use `New-InstallerFirewallException` to open a Windows Firewall rule on install (removed on uninstall) via the WiX Firewall extension. Scope the rule by port (with protocol) or by program. Place it inside a `Content` block; requires a per-machine install.

```powershell
New-InstallerDirectory -DirectoryName "My App" -Content {
    New-InstallerFirewallException -Name 'My App HTTPS' -Port '8443' -Protocol tcp -Scope any -Profile all
}
```

`-Profile` accepts `all`/`domain`/`private`/`public`; `-Scope` accepts `any`/`localSubnet`; `-IgnoreFailure` lets the install continue if the rule cannot be created. The pinned WiX v3 firewall extension authors **inbound** rules only (outbound rules require WiX v4). See [examples/18-firewall-exception.ps1](examples/18-firewall-exception.ps1).

## Build Correctness

PSMSI authors deterministic, content-hashed component GUIDs (derived from the upgrade code and install location) so they stay constant across versions — a requirement for upgrade, patch and repair to work. Always pass a **static** `-UpgradeCode` (never `New-Guid` per build). `New-Installer` emits an explicit `MajorUpgrade` (block downgrades, allow same-version reinstall, `RemoveExistingProducts` scheduled `afterInstallValidate`), and light-time ICE validation — including ICE38/ICE57 for per-user keypath correctness — is run rather than suppressed.

## User Interfaces

You can customize the user interface of the installer by using the `UserInterface` parameter of `New-Installer` along with `New-InstallerUserInterface`.&#x20;

User interfaces can include custom graphics and EULAs for your installer.&#x20;

```powershell
 $UserInterface = New-InstallerUserInterface -Eula (Join-Path $PSScriptRoot 'eula.rtf') -TopBanner (Join-Path $PSScriptRoot "banner.png") -Welcome (Join-Path $PSScriptRoot "welcome.png")
```

### Ironman Software Free Tools

For more free tools, visit the [Ironman Software free tools index](https://ironmansoftware.com/free-powershell-tools). 
