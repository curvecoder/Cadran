<#
.SYNOPSIS
    Updates a Windows installation of Cadran to the latest (or a given) GitHub release.

.DESCRIPTION
    Downloads the win-x64 archive of the release and SHA256SUMS.txt, checks the archive hash,
    stops Cadran (NSSM service, or tray launcher and server), keeps a snapshot of the
    installation, extracts the new version over it, restarts what was running and checks that
    the server answers. If the new files cannot be installed or the new version does not answer,
    the snapshot is put back and what was running is started again on the previous version.

    The database (app\data), the backups (app\backups), launcher.json and the saved database
    key (%LOCALAPPDATA%\Cadran\dbkey.dat) are kept: the archive contains none of them.

.PARAMETER InstallDir
    Folder that holds app\Cadran.exe. Defaults to the folder of this script.

.PARAMETER Version
    Release to install, for example 1.5.0 or v1.5.0. Defaults to the latest release.
    An older version can be given to go back; use -Force to reinstall the same version.

.PARAMETER ServiceName
    Name of the Windows service (NSSM) running Cadran, if any. Defaults to Cadran.

.PARAMETER Url
    Local address used to stop the server and check that it answers.
    Defaults to http://localhost:<Port from launcher.json, or 5000>.

.PARAMETER CheckOnly
    Only reports whether an update is available.

.EXAMPLE
    .\update-cadran.ps1 -CheckOnly
.EXAMPLE
    .\update-cadran.ps1 -InstallDir C:\Cadran
#>
[CmdletBinding()]
param (
    [string]$InstallDir = $PSScriptRoot,
    [string]$Version = "",
    [string]$ServiceName = "Cadran",
    [string]$Repository = "curvecoder/Cadran",
    [string]$Url = "",
    [switch]$Force,
    [switch]$CheckOnly,
    [int]$KeepSnapshots = 3,
    [int]$HealthTimeoutSeconds = 90
)

$UserAgent = "Cadran-Updater"
$SnapshotFolderName = "update-backups"

function ConvertTo-CadranVersion([string]$Text) {
    if ($Text -notmatch '^v?(\d+\.\d+\.\d+)') {
        throw "'$Text' is not a Cadran version (expected X.Y.Z)."
    }
    return [version]$Matches[1]
}

function Get-InstalledCadranVersion([string]$InstallDir) {
    $versionFile = Join-Path $InstallDir "VERSION"
    if (-not (Test-Path $versionFile)) {
        return $null
    }
    return ConvertTo-CadranVersion ((Get-Content -Path $versionFile -Raw).Trim())
}

function Test-CadranUpdateRequired {
    param ([AllowNull()][version]$Installed, [version]$Target, [switch]$Force)
    if ($Force -or $null -eq $Installed) {
        return $true
    }
    return $Target -gt $Installed
}

function Get-CadranReleaseAsset($Release, [string]$Name) {
    $asset = @($Release.assets | Where-Object { $_.name -eq $Name }) | Select-Object -First 1
    if ($null -eq $asset) {
        throw "Release $($Release.tag_name) has no file named $Name."
    }
    return $asset
}

function Get-ExpectedSha256([string]$Sums, [string]$FileName) {
    # package-release.ps1 writes the file with a UTF-8 BOM, which .NET does not count as whitespace.
    foreach ($line in ($Sums.TrimStart([char]0xFEFF) -split "`r?`n")) {
        if ($line -match '^\s*([0-9a-fA-F]+)\s+\*?(.+?)\s*$' -and $Matches[2] -eq $FileName) {
            return $Matches[1].ToLowerInvariant()
        }
    }
    throw "SHA256SUMS.txt has no line for $FileName."
}

function Assert-CadranArchiveChecksum([string]$Path, [string]$Expected) {
    $actual = (Get-FileHash -Path $Path -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -ne $Expected.ToLowerInvariant()) {
        throw "Checksum mismatch for $(Split-Path $Path -Leaf): expected $Expected, got $actual. The download is corrupt or was altered."
    }
}

function Get-CadranLauncherSettings([string]$InstallDir) {
    $settings = [pscustomobject]@{ Port = 5000; AutoStartServer = $true }
    $file = Join-Path $InstallDir "launcher.json"
    if (-not (Test-Path $file)) {
        return $settings
    }
    $json = Get-Content -Path $file -Raw | ConvertFrom-Json
    if ($null -ne $json.Port) { $settings.Port = [int]$json.Port }
    if ($null -ne $json.AutoStartServer) { $settings.AutoStartServer = [bool]$json.AutoStartServer }
    return $settings
}

function Assert-CadranInstallDirectory([string]$InstallDir) {
    if (-not (Test-Path (Join-Path $InstallDir "app\Cadran.exe"))) {
        throw "No Cadran installation in '$InstallDir' (app\Cadran.exe not found). Pass -InstallDir."
    }
}

function New-CadranUpdateSnapshot([string]$InstallDir, [string]$SnapshotRoot, [string]$Label) {
    $snapshot = Join-Path $SnapshotRoot ("pre-update-{0}-{1}" -f $Label, (Get-Date -Format "yyyyMMdd-HHmmss"))
    New-Item -ItemType Directory -Path $snapshot -Force | Out-Null
    $installFull = (Resolve-Path $InstallDir).Path.TrimEnd('\')
    $excluded = @(
        (Join-Path $installFull $SnapshotFolderName),
        (Join-Path $installFull "app\backups"),
        $SnapshotRoot.TrimEnd('\')
    )
    Get-ChildItem -Path $installFull -Recurse -Force -File | Where-Object {
        $file = $_.FullName
        -not ($excluded | Where-Object { $file.StartsWith($_ + '\', [System.StringComparison]::OrdinalIgnoreCase) })
    } | ForEach-Object {
        $target = Join-Path $snapshot $_.FullName.Substring($installFull.Length + 1)
        New-Item -ItemType Directory -Path (Split-Path $target -Parent) -Force | Out-Null
        Copy-Item -Path $_.FullName -Destination $target -Force
    }
    return $snapshot
}

function Restore-CadranUpdateSnapshot([string]$Snapshot, [string]$InstallDir) {
    # WAL and SHM files written by the newer version belong to its database: left next to the
    # restored database, SQLite would replay them onto it.
    Get-ChildItem -Path (Join-Path $InstallDir "app\data") -Filter "cadran.db*" -File -ErrorAction SilentlyContinue |
        Remove-Item -Force
    Copy-Item -Path (Join-Path $Snapshot "*") -Destination $InstallDir -Recurse -Force
}

function Remove-OldCadranUpdateSnapshots([string]$SnapshotRoot, [int]$Keep) {
    if (-not (Test-Path $SnapshotRoot)) {
        return
    }
    Get-ChildItem -Path $SnapshotRoot -Directory -Filter "pre-update-*" |
        Sort-Object LastWriteTime -Descending |
        Select-Object -Skip $Keep |
        Remove-Item -Recurse -Force
}

function Install-CadranArchive([string]$Archive, [string]$InstallDir, [switch]$ServerOnly) {
    $staging = Join-Path ([System.IO.Path]::GetTempPath()) ("cadran-update-" + [guid]::NewGuid().ToString("N"))
    try {
        Expand-Archive -Path $Archive -DestinationPath $staging -Force
        if ($ServerOnly) {
            Copy-Item -Path (Join-Path $staging "app\*") -Destination (Join-Path $InstallDir "app") -Recurse -Force
            # Archives up to 1.4.0 have no VERSION file; Invoke-CadranUpdate writes it after installing.
            $versionFile = Join-Path $staging "VERSION"
            if (Test-Path $versionFile) {
                Copy-Item -Path $versionFile -Destination $InstallDir -Force
            }
            return
        }
        Copy-Item -Path (Join-Path $staging "*") -Destination $InstallDir -Recurse -Force
    }
    finally {
        Remove-Item -Path $staging -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Get-CadranRelease([string]$Repository, [string]$Version) {
    $api = "https://api.github.com/repos/$Repository/releases"
    $uri = if ([string]::IsNullOrWhiteSpace($Version)) { "$api/latest" } else { "$api/tags/v$(ConvertTo-CadranVersion $Version)" }
    return Invoke-RestMethod -Uri $uri -UserAgent $UserAgent -UseBasicParsing
}

function Test-CadranServerResponse([string]$Url) {
    try {
        Invoke-WebRequest -Uri $Url -UserAgent $UserAgent -UseBasicParsing -TimeoutSec 5 | Out-Null
        return $true
    }
    catch [System.Net.WebException] {
        # An HTTP error status still proves the server is listening; only a missing response
        # (connection refused, timeout) means it is not up yet.
        return $null -ne $_.Exception.Response
    }
}

function Wait-CadranServer([string]$Url, [int]$TimeoutSeconds) {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if (Test-CadranServerResponse $Url) {
            return $true
        }
        Start-Sleep -Seconds 2
    }
    return $false
}

function Get-CadranProcesses([string]$ExecutablePath) {
    @(Get-Process -ErrorAction SilentlyContinue | Where-Object {
        $_.Path -and [string]::Equals($_.Path, $ExecutablePath, [System.StringComparison]::OrdinalIgnoreCase)
    })
}

function Stop-CadranServer([string]$InstallDir, [string]$Url) {
    $serverPath = Join-Path $InstallDir "app\Cadran.exe"
    $processes = Get-CadranProcesses $serverPath
    if ($processes.Count -eq 0) {
        return
    }
    try {
        Invoke-RestMethod -Uri "$Url/api/system/shutdown" -Method Post -UserAgent $UserAgent -UseBasicParsing -TimeoutSec 5 | Out-Null
    }
    catch [System.Net.WebException] {
        Write-Warning "The server did not accept the shutdown request ($($_.Exception.Message)); it will be stopped after the grace period."
    }
    $deadline = (Get-Date).AddSeconds(15)
    while ((Get-Date) -lt $deadline -and (Get-CadranProcesses $serverPath).Count -gt 0) {
        Start-Sleep -Milliseconds 500
    }
    Stop-CadranProcesses (Get-CadranProcesses $serverPath)
}

function Stop-CadranProcesses($Processes) {
    # Stop-Process returns before the process has released its files; copying over cadran.db
    # right after would fail with a sharing violation.
    foreach ($process in $Processes) {
        $process | Stop-Process -Force
        $process.WaitForExit(15000) | Out-Null
    }
}

function Stop-CadranInstallation($Context) {
    if ($Context.Service) {
        Write-Host "Stopping service $($Context.Service.Name)..."
        Stop-Service -Name $Context.Service.Name
        return
    }
    $launchers = Get-CadranProcesses $Context.LauncherPath
    if ($launchers.Count -gt 0) {
        Write-Host "Closing Cadran.Launcher..."
        Stop-CadranProcesses $launchers
    }
    Write-Host "Stopping the Cadran server..."
    Stop-CadranServer -InstallDir $Context.InstallDir -Url $Context.Url
}

function Start-CadranInstallation($Context) {
    if ($Context.Service) {
        Write-Host "Starting service $($Context.Service.Name)..."
        Start-Service -Name $Context.Service.Name
        return $true
    }
    if (-not $Context.LauncherWasRunning) {
        return $false
    }
    Write-Host "Starting Cadran.Launcher..."
    Start-Process -FilePath $Context.LauncherPath -WorkingDirectory $Context.InstallDir
    return (Get-CadranLauncherSettings $Context.InstallDir).AutoStartServer
}

function Update-CadranInstallation($Context, [string]$Archive, [version]$Target, [string]$Label, [int]$HealthTimeoutSeconds) {
    Stop-CadranInstallation $Context
    # From here on Cadran is stopped: whatever fails (locked file, full disk), the finally blocks put
    # the previous installation back and restart it before the original error reaches the caller.
    $snapshot = $null
    try {
        $snapshot = New-CadranUpdateSnapshot -InstallDir $Context.InstallDir -SnapshotRoot (Join-Path $Context.InstallDir $SnapshotFolderName) -Label $Label
    }
    finally {
        if (-not $snapshot) {
            Write-Warning "Cannot take a snapshot of $($Context.InstallDir); the installation was not changed."
            Start-CadranInstallation $Context | Out-Null
        }
    }
    Write-Host "Snapshot of the current installation: $snapshot"

    $installed = $false
    try {
        Install-CadranArchive -Archive $Archive -InstallDir $Context.InstallDir -ServerOnly:([bool]$Context.Service)
        [System.IO.File]::WriteAllText((Join-Path $Context.InstallDir "VERSION"), "$Target")
        $installed = $true
    }
    finally {
        if (-not $installed) {
            Write-Warning "Installation of Cadran $Target failed. Restoring the previous installation from $snapshot."
            Restore-CadranUpdateSnapshot -Snapshot $snapshot -InstallDir $Context.InstallDir
            Start-CadranInstallation $Context | Out-Null
        }
    }
    $expectServer = Start-CadranInstallation $Context
    if ($expectServer -and -not (Wait-CadranServer -Url $Context.Url -TimeoutSeconds $HealthTimeoutSeconds)) {
        Write-Warning "Cadran $Target did not answer on $($Context.Url) within $HealthTimeoutSeconds s. Restoring the previous installation."
        Stop-CadranInstallation $Context
        Restore-CadranUpdateSnapshot -Snapshot $snapshot -InstallDir $Context.InstallDir
        Start-CadranInstallation $Context | Out-Null
        throw "Update to $Target failed; the previous installation was restored from $snapshot."
    }
    return $expectServer
}

function Invoke-CadranUpdate {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

    Assert-CadranInstallDirectory $InstallDir
    $installDirFull = (Resolve-Path $InstallDir).Path
    $installed = Get-InstalledCadranVersion $installDirFull
    $release = Get-CadranRelease -Repository $Repository -Version $Version
    $target = ConvertTo-CadranVersion $release.tag_name
    $installedLabel = if ($installed) { "$installed" } else { "unknown" }
    Write-Host "Installed version: $installedLabel. Release: $target."

    if (-not (Test-CadranUpdateRequired -Installed $installed -Target $target -Force:$Force)) {
        Write-Host "Cadran is up to date." -ForegroundColor Green
        return
    }
    if ($CheckOnly) {
        Write-Host "Version $target is available. Run this script without -CheckOnly to install it." -ForegroundColor Yellow
        return
    }

    $archiveName = "Cadran-$target-win-x64.zip"
    $download = Join-Path ([System.IO.Path]::GetTempPath()) ("cadran-download-" + [guid]::NewGuid().ToString("N"))
    New-Item -ItemType Directory -Path $download -Force | Out-Null
    try {
        Write-Host "Downloading $archiveName..."
        $archive = Join-Path $download $archiveName
        Invoke-WebRequest -Uri (Get-CadranReleaseAsset $release $archiveName).browser_download_url -OutFile $archive -UserAgent $UserAgent -UseBasicParsing
        $sums = (Invoke-WebRequest -Uri (Get-CadranReleaseAsset $release "SHA256SUMS.txt").browser_download_url -UserAgent $UserAgent -UseBasicParsing).Content
        if ($sums -is [byte[]]) { $sums = [System.Text.Encoding]::UTF8.GetString($sums) }
        Assert-CadranArchiveChecksum -Path $archive -Expected (Get-ExpectedSha256 -Sums $sums -FileName $archiveName)
        Write-Host "Checksum verified."

        $launcherPath = Join-Path $installDirFull "Cadran.Launcher.exe"
        $context = [pscustomobject]@{
            InstallDir         = $installDirFull
            LauncherPath       = $launcherPath
            Service            = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
            LauncherWasRunning = (Get-CadranProcesses $launcherPath).Count -gt 0
            Url                = if ($Url) { $Url.TrimEnd('/') } else { "http://localhost:$((Get-CadranLauncherSettings $installDirFull).Port)" }
        }

        $expectServer = Update-CadranInstallation -Context $context -Archive $archive -Target $target -Label $installedLabel -HealthTimeoutSeconds $HealthTimeoutSeconds
        Remove-OldCadranUpdateSnapshots -SnapshotRoot (Join-Path $installDirFull $SnapshotFolderName) -Keep $KeepSnapshots
        $state = if ($expectServer) { "and answers on $($context.Url)" } else { "(not started: it was not running before the update)" }
        Write-Host "Cadran $target is installed $state." -ForegroundColor Green
    }
    finally {
        Remove-Item -Path $download -Recurse -Force -ErrorAction SilentlyContinue
    }
}

# Dot-sourcing (tests) only loads the functions; running the script performs the update.
if ($MyInvocation.InvocationName -ne '.') {
    Invoke-CadranUpdate
}
