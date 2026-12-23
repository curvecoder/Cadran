# scripts/Assert-ReleaseTraces.ps1
# Fails when a file of a staged release names a folder of the machine that built it. Called before an archive is written.
# The terms are the parent folders of the repository, the user profile and the lines of an optional private list
# (one word or path per line, kept outside the repository so that the words being kept out of a release are not
# themselves published). The list is read from -PrivateTermsFile, else from $env:CADRAN_RELEASE_PRIVATE_TERMS, else
# from %USERPROFILE%\.tidhold\release-private-terms.txt.
[CmdletBinding()]
param (
    [Parameter(Mandatory)]
    [string]$Folder,

    [string]$PrivateTermsFile = $(if ($env:CADRAN_RELEASE_PRIVATE_TERMS) { $env:CADRAN_RELEASE_PRIVATE_TERMS } else { Join-Path $env:USERPROFILE ".tidhold/release-private-terms.txt" })
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$terms = @((Split-Path $repositoryRoot), $env:USERPROFILE)
if (Test-Path $PrivateTermsFile) {
    $terms += @(Get-Content $PrivateTermsFile | ForEach-Object { $_.Trim() } | Where-Object { $_ })
}
$terms = @($terms | Where-Object { $_ } | Select-Object -Unique)

dotnet run --project (Join-Path $repositoryRoot "tools/Cadran.ReleaseTraces") -c Release -- $Folder @terms
if ($LASTEXITCODE -ne 0) {
    throw "The release in $Folder holds a path or word of this machine (listed above). No archive was written."
}
