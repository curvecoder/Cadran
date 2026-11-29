# Pester 3.x/4.x syntax, so that the Pester 3.4 bundled with Windows PowerShell 5.1 runs these tests.
# Kept ASCII: Windows PowerShell 5.1 reads a script without BOM in the ANSI code page.
$scriptPath = Join-Path $PSScriptRoot "..\..\scripts\update-cadran.ps1"
. $scriptPath

function New-TestDirectory {
    $path = Join-Path ([System.IO.Path]::GetTempPath()) ("cadran-update-tests-" + [guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory -Path $path -Force | Out-Null
    return $path
}

Describe "ConvertTo-CadranVersion" {
    It "ConvertTo-CadranVersion_WhenTagHasVPrefix_ReturnsVersion" {
        (ConvertTo-CadranVersion "v1.4.0") | Should Be ([version]"1.4.0")
    }
    It "ConvertTo-CadranVersion_WhenTextHasPrereleaseAndBuild_IgnoresSuffix" {
        (ConvertTo-CadranVersion "1.4.1-alpha.0.2+9547bfa") | Should Be ([version]"1.4.1")
    }
    It "ConvertTo-CadranVersion_WhenTextIsNotAVersion_Throws" {
        { ConvertTo-CadranVersion "latest" } | Should Throw
    }
}

Describe "Get-InstalledCadranVersion" {
    It "Get-InstalledCadranVersion_WhenVersionFileExists_ReturnsItsVersion" {
        $dir = New-TestDirectory
        Set-Content -Path (Join-Path $dir "VERSION") -Value "1.5.0" -NoNewline
        (Get-InstalledCadranVersion $dir) | Should Be ([version]"1.5.0")
        Remove-Item $dir -Recurse -Force
    }
    It "Get-InstalledCadranVersion_WhenVersionFileIsMissing_ReturnsNull" {
        $dir = New-TestDirectory
        (Get-InstalledCadranVersion $dir) | Should BeNullOrEmpty
        Remove-Item $dir -Recurse -Force
    }
}

Describe "Test-CadranUpdateRequired" {
    It "Test-CadranUpdateRequired_WhenTargetIsNewer_ReturnsTrue" {
        (Test-CadranUpdateRequired -Installed ([version]"1.4.0") -Target ([version]"1.5.0")) | Should Be $true
    }
    It "Test-CadranUpdateRequired_WhenVersionsAreEqual_ReturnsFalse" {
        (Test-CadranUpdateRequired -Installed ([version]"1.5.0") -Target ([version]"1.5.0")) | Should Be $false
    }
    It "Test-CadranUpdateRequired_WhenTargetIsOlder_ReturnsFalse" {
        (Test-CadranUpdateRequired -Installed ([version]"1.5.0") -Target ([version]"1.4.0")) | Should Be $false
    }
    It "Test-CadranUpdateRequired_WhenInstalledVersionIsUnknown_ReturnsTrue" {
        (Test-CadranUpdateRequired -Installed $null -Target ([version]"1.5.0")) | Should Be $true
    }
    It "Test-CadranUpdateRequired_WhenForcedOnSameVersion_ReturnsTrue" {
        (Test-CadranUpdateRequired -Installed ([version]"1.5.0") -Target ([version]"1.5.0") -Force) | Should Be $true
    }
}

Describe "Get-CadranReleaseAsset" {
    $release = [pscustomobject]@{
        tag_name = "v1.5.0"
        assets   = @(
            [pscustomobject]@{ name = "Cadran-1.5.0-linux-x64.tar.gz"; browser_download_url = "https://example.test/linux" },
            [pscustomobject]@{ name = "Cadran-1.5.0-win-x64.zip"; browser_download_url = "https://example.test/win" },
            [pscustomobject]@{ name = "SHA256SUMS.txt"; browser_download_url = "https://example.test/sums" }
        )
    }
    It "Get-CadranReleaseAsset_WhenAssetExists_ReturnsIt" {
        (Get-CadranReleaseAsset -Release $release -Name "Cadran-1.5.0-win-x64.zip").browser_download_url | Should Be "https://example.test/win"
    }
    It "Get-CadranReleaseAsset_WhenAssetIsMissing_Throws" {
        { Get-CadranReleaseAsset -Release $release -Name "Cadran-1.5.0-osx-x64.zip" } | Should Throw
    }
}

Describe "Get-ExpectedSha256" {
    $sums = "aaaa1111  Cadran-1.5.0-linux-x64.tar.gz`nBBBB2222  Cadran-1.5.0-win-x64.zip`n"
    It "Get-ExpectedSha256_WhenFileIsListed_ReturnsLowercaseHash" {
        (Get-ExpectedSha256 -Sums $sums -FileName "Cadran-1.5.0-win-x64.zip") | Should BeExactly "bbbb2222"
    }
    It "Get-ExpectedSha256_WhenFirstLineStartsWithBom_ReturnsHash" {
        $windowsSums = [char]0xFEFF + "cccc3333  Cadran-1.5.0-win-x64.zip`r`nBBBB2222  Cadran-1.5.0-linux-x64.tar.gz`r`n"
        (Get-ExpectedSha256 -Sums $windowsSums -FileName "Cadran-1.5.0-win-x64.zip") | Should BeExactly "cccc3333"
    }
    It "Get-ExpectedSha256_WhenFileIsNotListed_Throws" {
        { Get-ExpectedSha256 -Sums $sums -FileName "other.zip" } | Should Throw
    }
}

Describe "Assert-CadranArchiveChecksum" {
    It "Assert-CadranArchiveChecksum_WhenHashMatches_DoesNotThrow" {
        $dir = New-TestDirectory
        $file = Join-Path $dir "archive.zip"
        [System.IO.File]::WriteAllText($file, "content")
        $hash = (Get-FileHash -Path $file -Algorithm SHA256).Hash.ToLowerInvariant()
        { Assert-CadranArchiveChecksum -Path $file -Expected $hash } | Should Not Throw
        Remove-Item $dir -Recurse -Force
    }
    It "Assert-CadranArchiveChecksum_WhenHashDiffers_Throws" {
        $dir = New-TestDirectory
        $file = Join-Path $dir "archive.zip"
        [System.IO.File]::WriteAllText($file, "content")
        { Assert-CadranArchiveChecksum -Path $file -Expected "0000" } | Should Throw
        Remove-Item $dir -Recurse -Force
    }
}

Describe "Get-CadranLauncherSettings" {
    It "Get-CadranLauncherSettings_WhenFileIsMissing_ReturnsDefaults" {
        $dir = New-TestDirectory
        $settings = Get-CadranLauncherSettings $dir
        $settings.Port | Should Be 5000
        $settings.AutoStartServer | Should Be $true
        Remove-Item $dir -Recurse -Force
    }
    It "Get-CadranLauncherSettings_WhenFileSetsPort_ReturnsThatPort" {
        $dir = New-TestDirectory
        Set-Content -Path (Join-Path $dir "launcher.json") -Value '{ "Port": 5123, "AutoStartServer": false }'
        $settings = Get-CadranLauncherSettings $dir
        $settings.Port | Should Be 5123
        $settings.AutoStartServer | Should Be $false
        Remove-Item $dir -Recurse -Force
    }
}

Describe "New-CadranUpdateSnapshot and Restore-CadranUpdateSnapshot" {
    It "New-CadranUpdateSnapshot_WhenInstallHasBackups_CopiesEverythingExceptBackups" {
        $install = New-TestDirectory
        New-Item -ItemType Directory -Path (Join-Path $install "app\data"), (Join-Path $install "app\backups") -Force | Out-Null
        Set-Content -Path (Join-Path $install "app\Cadran.exe") -Value "old"
        Set-Content -Path (Join-Path $install "app\data\cadran.db") -Value "db"
        Set-Content -Path (Join-Path $install "app\backups\cadran_backup.db") -Value "backup"
        $snapshotRoot = Join-Path $install "update-backups"

        $snapshot = New-CadranUpdateSnapshot -InstallDir $install -SnapshotRoot $snapshotRoot -Label "1.4.0"

        (Test-Path (Join-Path $snapshot "app\Cadran.exe")) | Should Be $true
        (Test-Path (Join-Path $snapshot "app\data\cadran.db")) | Should Be $true
        (Test-Path (Join-Path $snapshot "app\backups")) | Should Be $false
        (Test-Path (Join-Path $snapshot "update-backups")) | Should Be $false
        Remove-Item $install -Recurse -Force
    }
    It "Restore-CadranUpdateSnapshot_WhenNewVersionLeftWalFile_RestoresDatabaseWithoutWal" {
        $install = New-TestDirectory
        New-Item -ItemType Directory -Path (Join-Path $install "app\data") -Force | Out-Null
        Set-Content -Path (Join-Path $install "app\Cadran.exe") -Value "old"
        Set-Content -Path (Join-Path $install "app\data\cadran.db") -Value "old-db"
        $snapshot = New-CadranUpdateSnapshot -InstallDir $install -SnapshotRoot (Join-Path $install "update-backups") -Label "1.4.0"
        Set-Content -Path (Join-Path $install "app\Cadran.exe") -Value "new"
        Set-Content -Path (Join-Path $install "app\data\cadran.db") -Value "new-db"
        Set-Content -Path (Join-Path $install "app\data\cadran.db-wal") -Value "wal"

        Restore-CadranUpdateSnapshot -Snapshot $snapshot -InstallDir $install

        (Get-Content (Join-Path $install "app\Cadran.exe")) | Should Be "old"
        (Get-Content (Join-Path $install "app\data\cadran.db")) | Should Be "old-db"
        (Test-Path (Join-Path $install "app\data\cadran.db-wal")) | Should Be $false
        Remove-Item $install -Recurse -Force
    }
    It "Remove-OldCadranUpdateSnapshots_WhenMoreThanKept_DeletesOldest" {
        $root = New-TestDirectory
        $ageInMinutes = @{ a = 40; b = 30; c = 20; d = 10 }
        $ageInMinutes.Keys | ForEach-Object {
            $p = New-Item -ItemType Directory -Path (Join-Path $root "pre-update-$_") -Force
            $p.LastWriteTime = (Get-Date).AddMinutes(-$ageInMinutes[$_])
        }

        Remove-OldCadranUpdateSnapshots -SnapshotRoot $root -Keep 2

        @(Get-ChildItem $root -Directory).Count | Should Be 2
        (Test-Path (Join-Path $root "pre-update-a")) | Should Be $false
        Remove-Item $root -Recurse -Force
    }
}

Describe "Install-CadranArchive" {
    function New-TestArchive([string]$Root) {
        $content = Join-Path $Root "content"
        New-Item -ItemType Directory -Path (Join-Path $content "app\data"), (Join-Path $content "app\backups") -Force | Out-Null
        Set-Content -Path (Join-Path $content "Cadran.Launcher.exe") -Value "launcher-new"
        Set-Content -Path (Join-Path $content "app\Cadran.exe") -Value "server-new"
        Set-Content -Path (Join-Path $content "VERSION") -Value "1.5.0" -NoNewline
        $zip = Join-Path $Root "Cadran-1.5.0-win-x64.zip"
        Compress-Archive -Path "$content\*" -DestinationPath $zip
        return $zip
    }
    function New-TestInstall([string]$Root) {
        $install = Join-Path $Root "install"
        New-Item -ItemType Directory -Path (Join-Path $install "app\data") -Force | Out-Null
        Set-Content -Path (Join-Path $install "Cadran.Launcher.exe") -Value "launcher-old"
        Set-Content -Path (Join-Path $install "app\Cadran.exe") -Value "server-old"
        Set-Content -Path (Join-Path $install "app\data\cadran.db") -Value "db"
        Set-Content -Path (Join-Path $install "launcher.json") -Value '{ "Port": 5123 }'
        return $install
    }

    It "Install-CadranArchive_WhenFullInstall_ReplacesProgramAndKeepsData" {
        $root = New-TestDirectory
        $zip = New-TestArchive $root
        $install = New-TestInstall $root

        Install-CadranArchive -Archive $zip -InstallDir $install

        (Get-Content (Join-Path $install "Cadran.Launcher.exe")) | Should Be "launcher-new"
        (Get-Content (Join-Path $install "app\Cadran.exe")) | Should Be "server-new"
        (Get-Content (Join-Path $install "app\data\cadran.db")) | Should Be "db"
        (Get-Content (Join-Path $install "launcher.json")) | Should Be '{ "Port": 5123 }'
        (Get-Content (Join-Path $install "VERSION")) | Should Be "1.5.0"
        Remove-Item $root -Recurse -Force
    }
    It "Install-CadranArchive_WhenServerOnly_LeavesLauncherUntouched" {
        $root = New-TestDirectory
        $zip = New-TestArchive $root
        $install = New-TestInstall $root

        Install-CadranArchive -Archive $zip -InstallDir $install -ServerOnly

        (Get-Content (Join-Path $install "Cadran.Launcher.exe")) | Should Be "launcher-old"
        (Get-Content (Join-Path $install "app\Cadran.exe")) | Should Be "server-new"
        (Get-Content (Join-Path $install "VERSION")) | Should Be "1.5.0"
        Remove-Item $root -Recurse -Force
    }
}

Describe "Install-CadranArchive with an archive older than 1.5" {
    It "Install-CadranArchive_WhenServerOnlyAndArchiveHasNoVersionFile_InstallsServer" {
        $root = New-TestDirectory
        $content = Join-Path $root "content"
        New-Item -ItemType Directory -Path (Join-Path $content "app") -Force | Out-Null
        Set-Content -Path (Join-Path $content "app\Cadran.exe") -Value "server-new"
        $zip = Join-Path $root "Cadran-1.4.0-win-x64.zip"
        Compress-Archive -Path "$content\*" -DestinationPath $zip
        $install = Join-Path $root "install"
        New-Item -ItemType Directory -Path (Join-Path $install "app") -Force | Out-Null

        Install-CadranArchive -Archive $zip -InstallDir $install -ServerOnly

        (Get-Content (Join-Path $install "app\Cadran.exe")) | Should Be "server-new"
        Remove-Item $root -Recurse -Force
    }
}

Describe "Update-CadranInstallation when a step fails once Cadran is stopped" {
    # Stop/Start stand in for the NSSM service; the failures stand in for a locked file or a full disk.
    Mock Stop-CadranInstallation {}
    Mock Start-CadranInstallation { $true }
    Mock Wait-CadranServer { $true }

    function New-TestContext {
        $install = New-TestDirectory
        New-Item -ItemType Directory -Path (Join-Path $install "app\data") -Force | Out-Null
        Set-Content -Path (Join-Path $install "app\Cadran.exe") -Value "server-old"
        Set-Content -Path (Join-Path $install "app\data\cadran.db") -Value "old-db"
        Set-Content -Path (Join-Path $install "VERSION") -Value "1.4.0" -NoNewline
        return [pscustomobject]@{ InstallDir = $install; Service = [pscustomobject]@{ Name = "Cadran" }; Url = "http://127.0.0.1:5000" }
    }

    It "Update-CadranInstallation_WhenArchiveCannotBeInstalled_RestoresPreviousInstallationAndRestartsIt" {
        $context = New-TestContext
        Mock Install-CadranArchive {
            Set-Content -Path (Join-Path $InstallDir "app\Cadran.exe") -Value "server-partial"
            throw [System.IO.IOException]::new("The process cannot access the file 'Cadran.exe'.")
        }

        { Update-CadranInstallation -Context $context -Archive "Cadran-1.5.0-win-x64.zip" -Target ([version]"1.5.0") -Label "1.4.0" -HealthTimeoutSeconds 1 } |
            Should Throw "Cadran.exe"

        (Get-Content (Join-Path $context.InstallDir "app\Cadran.exe")) | Should Be "server-old"
        (Get-Content (Join-Path $context.InstallDir "VERSION")) | Should Be "1.4.0"
        Assert-MockCalled Start-CadranInstallation -Times 1 -Exactly -Scope It
        Remove-Item $context.InstallDir -Recurse -Force
    }
    It "Update-CadranInstallation_WhenSnapshotFails_RestartsWithoutInstalling" {
        $context = New-TestContext
        Mock Install-CadranArchive {}
        Mock New-CadranUpdateSnapshot { throw [System.IO.IOException]::new("There is not enough space on the disk.") }

        { Update-CadranInstallation -Context $context -Archive "Cadran-1.5.0-win-x64.zip" -Target ([version]"1.5.0") -Label "1.4.0" -HealthTimeoutSeconds 1 } |
            Should Throw "not enough space"

        Assert-MockCalled Install-CadranArchive -Times 0 -Exactly -Scope It
        Assert-MockCalled Start-CadranInstallation -Times 1 -Exactly -Scope It
        Remove-Item $context.InstallDir -Recurse -Force
    }
}

Describe "Assert-CadranInstallDirectory" {
    It "Assert-CadranInstallDirectory_WhenServerBinaryIsMissing_Throws" {
        $dir = New-TestDirectory
        { Assert-CadranInstallDirectory $dir } | Should Throw
        Remove-Item $dir -Recurse -Force
    }
}
