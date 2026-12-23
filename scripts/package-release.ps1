# scripts/package-release.ps1
[CmdletBinding()]
param (
    [string]$Version = "",
    [string]$DistDir = ""
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($Version)) {
    $latestTag = git describe --tags --abbrev=0 2>$null
    if ($latestTag -match '^v?(\d+\.\d+\.\d+.*)$') {
        $Version = $Matches[1]
    } else {
        $Version = "1.0.0"
    }
}

# Binaires publiés et archives vont hors du dépôt synchronisé (Directory.Build.props).
$artifactsPath = & "$PSScriptRoot/Get-ArtifactsPath.ps1"
if ([string]::IsNullOrWhiteSpace($DistDir)) {
    $DistDir = Join-Path $artifactsPath "dist"
}

function Write-Step ($message) {
    Write-Host "`n=== $message ===" -ForegroundColor Cyan
}

try {
    Write-Step "1. Preparing distribution directory ($DistDir)"
    if (Test-Path $DistDir) {
        Remove-Item -Path $DistDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $DistDir -Force | Out-Null

    $winPublishDir = Join-Path $artifactsPath "publish/Cadran-Windows"
    $linuxPublishDir = Join-Path $artifactsPath "publish/Cadran-Linux"

    Write-Step "2. Building Windows x64 self-contained package"
    & powershell.exe -ExecutionPolicy Bypass -File "./scripts/publish-windows.ps1" -SelfContained -OutputDir $winPublishDir
    if ($LASTEXITCODE -ne 0) { throw "Windows publish failed." }

    Copy-Item "README.md" (Join-Path $winPublishDir "README.md") -Force
    Copy-Item "LICENSE" (Join-Path $winPublishDir "LICENSE") -Force
    Copy-Item "scripts/update-cadran.ps1" (Join-Path $winPublishDir "update-cadran.ps1") -Force
    # update-cadran lit ce fichier pour connaître la version installée sans lancer le binaire.
    Set-Content -Path (Join-Path $winPublishDir "VERSION") -Value $Version -Encoding ASCII -NoNewline

    # A release names no folder of the machine that built it: the check stops the run before any archive is written.
    & "$PSScriptRoot/Assert-ReleaseTraces.ps1" -Folder $winPublishDir

    $winZip = Join-Path $DistDir "Cadran-$Version-win-x64.zip"
    Write-Host "Creating $winZip ..." -ForegroundColor Yellow
    Compress-Archive -Path "$winPublishDir\*" -DestinationPath $winZip -CompressionLevel Optimal

    Write-Step "3. Building Linux x64 self-contained package"
    if (Test-Path $linuxPublishDir) {
        Remove-Item -Path $linuxPublishDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $linuxPublishDir -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $linuxPublishDir "data") -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $linuxPublishDir "backups") -Force | Out-Null

    $linuxPublishArgs = @(
        "publish", "Ledger/Ledger.csproj",
        "-c", "Release",
        "-r", "linux-x64",
        "--self-contained", "true",
        "-p:CadranRelease=true",
        "-p:PublishSingleFile=true",
        "-p:IncludeNativeLibrariesForSelfExtract=true",
        "-o", $linuxPublishDir
    )
    & dotnet $linuxPublishArgs
    if ($LASTEXITCODE -ne 0) { throw "Linux publish failed." }

    Get-ChildItem -Path $linuxPublishDir -Filter "*.pdb" -Recurse | Remove-Item -Force
    Copy-Item "README.md" (Join-Path $linuxPublishDir "README.md") -Force
    Copy-Item "LICENSE" (Join-Path $linuxPublishDir "LICENSE") -Force
    Copy-Item "scripts/update-cadran.sh" (Join-Path $linuxPublishDir "update-cadran.sh") -Force
    [System.IO.File]::WriteAllText((Join-Path $linuxPublishDir "VERSION"), $Version)

    & "$PSScriptRoot/Assert-ReleaseTraces.ps1" -Folder $linuxPublishDir

    $linuxTar = Join-Path $DistDir "Cadran-$Version-linux-x64.tar.gz"
    Write-Host "Creating $linuxTar ..." -ForegroundColor Yellow
    # Sans ces options, bsdtar enregistre l'utilisateur Windows (uid 197609) : extraite par root dans un
    # conteneur non privilégié, l'archive échouait sur « Cannot change ownership ... Invalid argument ».
    tar -czf $linuxTar --uid 0 --gid 0 --uname root --gname root -C $linuxPublishDir .
    if ($LASTEXITCODE -ne 0) { throw "Creation of $linuxTar failed." }

    # Publiés aussi comme fichiers de la release, pour la première récupération sur une installation antérieure.
    Copy-Item "scripts/update-cadran.ps1" (Join-Path $DistDir "update-cadran.ps1") -Force
    Copy-Item "scripts/update-cadran.sh" (Join-Path $DistDir "update-cadran.sh") -Force

    Write-Step "4. Calculating SHA256 checksums"
    $checksumFile = Join-Path $DistDir "SHA256SUMS.txt"
    $lines = @()
    Get-ChildItem -Path $DistDir -File | Where-Object { $_.Name -ne "SHA256SUMS.txt" } | ForEach-Object {
        $hash = (Get-FileHash -Path $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        $lines += "$hash  $($_.Name)"
    }
    $lines | Set-Content -Path $checksumFile -Encoding UTF8

    Write-Host "`n[SUCCESS] Release packages generated in $DistDir :" -ForegroundColor Green
    Get-ChildItem -Path $DistDir | Select-Object Name, Length | Format-Table -AutoSize
    Write-Host "Checksums:" -ForegroundColor Cyan
    Get-Content $checksumFile
}
catch {
    Write-Host "`n[ERROR] Packaging failed: $_" -ForegroundColor Red
    exit 1
}
