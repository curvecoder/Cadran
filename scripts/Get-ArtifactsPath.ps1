# scripts/Get-ArtifactsPath.ps1
# Renvoie le dossier des fichiers régénérables (compilation, publication, tests, archives).
# Directory.Build.props est le seul endroit qui le définit : ce script le lui demande au lieu de le recalculer.
[CmdletBinding()]
param ()

$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$artifactsPath = dotnet msbuild (Join-Path $repositoryRoot 'Ledger/Ledger.csproj') -getProperty:ArtifactsPath -nologo
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($artifactsPath)) {
    throw "Impossible de lire la propriété ArtifactsPath de Directory.Build.props."
}

[System.IO.Path]::GetFullPath($artifactsPath.Trim())
