# Pester harness for PSMSI (issue #11). Validates that the module imports and that the core
# authoring paths produce real MSIs. Requires Pester 5+ and a Windows host (uses the bundled WiX
# tools). Set $env:PSMSI_MODULE to the module manifest to test a specific build; otherwise the
# Release build under bin\ is used.

BeforeAll {
    $modulePath = $env:PSMSI_MODULE
    if (-not $modulePath) {
        $modulePath = Join-Path $PSScriptRoot '..\bin\Release\netstandard2.0\PSMSI.psd1'
    }
    if (-not (Test-Path $modulePath)) {
        throw "PSMSI module not found at '$modulePath'. Build the project or set `$env:PSMSI_MODULE."
    }
    Import-Module $modulePath -Force -ErrorAction Stop

    $script:Work = Join-Path ([IO.Path]::GetTempPath()) ("psmsi-pester-" + [Guid]::NewGuid().ToString('n'))
    New-Item -ItemType Directory -Path $script:Work -Force | Out-Null
    $script:Upgrade = '1a73a1be-50e6-4e92-af03-586f4a9d9e82'

    function New-Payload {
        param($Name = 'app.txt', $Content = 'hello')
        $p = Join-Path $script:Work $Name
        Set-Content -Path $p -Value $Content
        $p
    }
}

AfterAll {
    if ($script:Work -and (Test-Path $script:Work)) {
        Remove-Item $script:Work -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Describe 'Module' {
    It 'imports and exports the core cmdlets' {
        $cmds = (Get-Command -Module PSMSI).Name
        $cmds | Should -Contain 'New-Installer'
        $cmds | Should -Contain 'New-InstallerFile'
        $cmds | Should -Contain 'New-InstallerTransform'
    }
}

Describe 'New-Installer' {
    It 'produces an MSI with the expected product metadata' {
        $out = Join-Path $script:Work 'basic'
        New-Installer -ProductName 'Pester Basic' -Manufacturer 'Acme' -UpgradeCode $script:Upgrade -Version 1.2.3 -RequiresElevation -Content {
            New-InstallerDirectory -PredefinedDirectory 'ProgramFilesFolder' -Content {
                New-InstallerDirectory -DirectoryName 'Pester Basic' -Content {
                    New-InstallerFile -Source (New-Payload)
                }
            }
        } -OutputDirectory $out | Out-Null

        $msi = Get-ChildItem $out -Filter *.msi | Select-Object -First 1
        $msi | Should -Not -BeNullOrEmpty
        $msi.Length | Should -BeGreaterThan 0
    }
}

Describe 'Recursive harvesting (#11)' {
    It 'harvests every file in a directory tree' {
        $src = Join-Path $script:Work 'harvestsrc'
        New-Item -ItemType Directory (Join-Path $src 'sub') -Force | Out-Null
        Set-Content (Join-Path $src 'a.txt') 'a'
        Set-Content (Join-Path $src 'b.txt') 'b'
        Set-Content (Join-Path $src 'sub\c.txt') 'c'

        $out = Join-Path $script:Work 'harvest'
        New-Installer -ProductName 'Pester Harvest' -Manufacturer 'Acme' -UpgradeCode $script:Upgrade -Version 1.0.0 -RequiresElevation -Content {
            New-InstallerDirectory -PredefinedDirectory 'ProgramFilesFolder' -Content {
                New-InstallerDirectory -DirectoryName 'Pester Harvest' -Content {
                    New-InstallerFile -Source $src -Recurse
                }
            }
        } -OutputDirectory $out | Out-Null

        $wxs = Get-Content ((Get-ChildItem $out -Filter *.wxs)[0].FullName) -Raw
        ([regex]::Matches($wxs, '<File ')).Count | Should -Be 3
        $wxs | Should -Match 'Name="sub"'
    }

    It 'throws when given a directory without -Recurse' {
        { New-InstallerFile -Source $script:Work } | Should -Throw
    }
}

Describe '64-bit marking (#11)' {
    It 'adds Win64="yes" to components for -Platform x64' {
        $out = Join-Path $script:Work 'x64'
        New-Installer -ProductName 'Pester64' -Manufacturer 'Acme' -UpgradeCode $script:Upgrade -Version 1.0.0 -Platform x64 -RequiresElevation -Content {
            New-InstallerDirectory -PredefinedDirectory 'ProgramFiles64Folder' -Content {
                New-InstallerDirectory -DirectoryName 'Pester64' -Content {
                    New-InstallerFile -Source (New-Payload)
                }
            }
        } -OutputDirectory $out | Out-Null

        $wxs = Get-Content ((Get-ChildItem $out -Filter *.wxs)[0].FullName) -Raw
        $wxs | Should -Match 'Win64="yes"'
    }

    It 'omits Win64 for the default x86 platform' {
        $out = Join-Path $script:Work 'x86'
        New-Installer -ProductName 'Pester86' -Manufacturer 'Acme' -UpgradeCode $script:Upgrade -Version 1.0.0 -RequiresElevation -Content {
            New-InstallerDirectory -PredefinedDirectory 'ProgramFilesFolder' -Content {
                New-InstallerDirectory -DirectoryName 'Pester86' -Content {
                    New-InstallerFile -Source (New-Payload)
                }
            }
        } -OutputDirectory $out | Out-Null

        $wxs = Get-Content ((Get-ChildItem $out -Filter *.wxs)[0].FullName) -Raw
        $wxs | Should -Not -Match 'Win64='
    }
}

Describe 'Transforms (#11)' {
    It 'produces an .mst from two MSIs' {
        $baseOut = Join-Path $script:Work 'tbase'
        $varOut  = Join-Path $script:Work 'tvar'
        # Same ProductId so the transform captures only the intended differences (a randomized
        # ProductCode would make the two packages an invalid transform pair).
        $productId = '6f9b2c10-4d83-4e57-9a21-0c5e7b8d34aa'
        $build = {
            param($name, $outdir)
            New-Installer -ProductName $name -Manufacturer 'Acme' -ProductId $productId -UpgradeCode $script:Upgrade -Version 1.0.0 -RequiresElevation -Content {
                New-InstallerDirectory -PredefinedDirectory 'ProgramFilesFolder' -Content {
                    New-InstallerDirectory -DirectoryName 'T' -Content {
                        New-InstallerFile -Source (New-Payload)
                    }
                }
            } -OutputDirectory $outdir | Out-Null
            (Get-ChildItem $outdir -Filter *.msi)[0].FullName
        }
        $baseMsi = & $build 'Pester Base' $baseOut
        $varMsi  = & $build 'Pester Variant' $varOut

        $mst = Join-Path $script:Work 'variant.mst'
        $result = New-InstallerTransform -BaseMsi $baseMsi -TargetMsi $varMsi -OutputFile $mst
        $result.FullName | Should -Exist
        $result.Length | Should -BeGreaterThan 0
    }
}
