# scripts/verify.ps1
[CmdletBinding()]
param (
    [string]$ProjectKey = "Fluxa",
    [string]$SonarHostUrl = $(if ($env:SONAR_HOST_URL) { $env:SONAR_HOST_URL } else { "http://localhost:9000" }),
    [string]$SonarToken = $env:SONAR_TOKEN
)

$ErrorActionPreference = 'Stop'

if (-not $SonarToken -and (Test-Path "$PSScriptRoot/.sonar-token")) {
    $SonarToken = (Get-Content "$PSScriptRoot/.sonar-token" -Raw).Trim()
}

function Write-Step ($message) {
    Write-Host "`n=== $message ===" -ForegroundColor Cyan
}

function Assert-LastExitCode ($errorMessage) {
    if ($LASTEXITCODE -ne 0) {
        throw "$errorMessage (Exit code: $LASTEXITCODE)"
    }
}

try {
    # 0. System prerequisites verification
    Write-Step "0. Checking prerequisites"
    $defaultJdkBin = "C:\Program Files\Microsoft\jdk-21.0.12.101-hotspot\bin"
    if (-not (Get-Command "java" -ErrorAction SilentlyContinue) -and (Test-Path "$defaultJdkBin\java.exe")) {
        $env:SONAR_JAVA_PATH = "$defaultJdkBin\java.exe"
        $env:PATH = "$defaultJdkBin;$env:PATH"
    }

    if (-not (Get-Command "java" -ErrorAction SilentlyContinue)) {
        throw "Java runtime not found in PATH. A JRE/JDK 17+ is required to execute SonarScanner."
    }

    if ([string]::IsNullOrWhiteSpace($SonarToken)) {
        throw "SonarQube authentication token is missing. Please set `$env:SONAR_TOKEN or pass -SonarToken."
    }

    # Compilation, résultats de tests et couverture vont hors du dépôt synchronisé (Directory.Build.props).
    $artifactsPath = & "$PSScriptRoot/scripts/Get-ArtifactsPath.ps1"
    $testResultsDir = Join-Path $artifactsPath "TestResults"
    # Couverture des scripts de wwwroot/js, mesurée dans Chromium par les tests E2E (JsCoverageRecorder).
    $jsCoverageReport = Join-Path $testResultsDir "js-coverage.lcov"
    Remove-Item -Path $testResultsDir -Recurse -Force -ErrorAction SilentlyContinue

    # 1. Restore local .NET tools
    Write-Step "1. Restoring local .NET tools"
    dotnet tool restore --verbosity quiet
    Assert-LastExitCode "Failed to restore local .NET tools."

    # 2. Code style and formatting check
    Write-Step "2. Verifying code style and formatting"
    dotnet format --verify-no-changes --verbosity diagnostic
    Assert-LastExitCode "Code does not comply with standard formatting rules."

    # 3. Initialize SonarScanner analysis
    Write-Step "3. Initializing SonarScanner analysis"
    dotnet sonarscanner begin `
        /k:"$ProjectKey" `
        /d:sonar.host.url="$SonarHostUrl" `
        /d:sonar.token="$SonarToken" `
        /d:sonar.qualitygate.wait=true `
        /d:sonar.cs.roslyn.ignoreIssues=true `
        /d:sonar.cs.opencover.reportsPaths="$testResultsDir/**/coverage.opencover.xml" `
        /d:sonar.cs.vstest.reportsPaths="$testResultsDir/*.trx" `
        /d:sonar.javascript.lcov.reportPaths="$jsCoverageReport" `
        /d:sonar.exclusions="**/Migrations/**,**/wwwroot/lib/**,**/wwwroot/css/fonts.css,verify.ps1,**/*.ps1" `
        /d:sonar.coverage.exclusions="**/Migrations/**,**/wwwroot/lib/**,**/Cadran.Launcher/UI/**,**/Cadran.Launcher/Program.cs,verify.ps1,**/*.ps1" `
        /d:sonar.cpd.exclusions="**/Migrations/**,**/wwwroot/lib/**,**/wwwroot/css/fonts.css,verify.ps1,**/*.ps1"
    Assert-LastExitCode "Failed to initialize SonarScanner."

    # 4. Strict compilation with warnings as errors
    Write-Step "4. Strict compilation (Release mode, warnings as errors)"
    dotnet build --configuration Release --no-incremental -warnaserror
    Assert-LastExitCode "Compilation failed or contains compiler warnings."

    # 4b. Download Playwright browsers
    Write-Step "4b. Installing Playwright headless browsers"
    $playwrightScript = Join-Path $artifactsPath "bin/Ledger.Tests.E2E/release/playwright.ps1"
    if (Test-Path $playwrightScript) {
        & powershell.exe -ExecutionPolicy Bypass -File $playwrightScript install chromium
        Assert-LastExitCode "Failed to install Playwright browser."
    }

    # 5. Execute test suite with code coverage
    Write-Step "5. Executing test suites with code coverage"
    # Variable retirée même sur Ctrl+C : sinon les tests E2E lancés ensuite à la main écriraient encore le rapport.
    $env:CADRAN_E2E_JS_COVERAGE = $jsCoverageReport
    try {
        dotnet test --no-build --configuration Release --logger "trx" --collect:"XPlat Code Coverage;Format=opencover" --results-directory $testResultsDir -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Exclude="[FileForge*]*,[LocaleForge*]*,[StatementForge*]*,[SqliteForge*]*"
    }
    finally {
        Remove-Item Env:CADRAN_E2E_JS_COVERAGE -ErrorAction SilentlyContinue
    }
    Assert-LastExitCode "One or more tests failed."

    # 5b. Update scripts shipped in the release archives (not covered by dotnet test)
    Write-Step "5b. Testing update-cadran.ps1 (Pester)"
    Import-Module Pester -MaximumVersion 4.99
    $pester = Invoke-Pester -Script "./tests/scripts/update-cadran.Tests.ps1" -PassThru -Quiet
    Write-Host "Pester: $($pester.PassedCount) passed, $($pester.FailedCount) failed."
    if ($pester.FailedCount -gt 0) { throw "update-cadran.ps1 tests failed." }

    Write-Step "5c. Testing update-cadran.sh (bash)"
    # wsl -l -q writes UTF-16: the NUL characters are dropped before reading the names.
    $distribution = if (Get-Command wsl -ErrorAction SilentlyContinue) {
        @((wsl -l -q) -replace "`0", "" | Where-Object { $_.Trim() -and $_ -notlike "docker-desktop*" }) | Select-Object -First 1
    }
    if (-not $distribution) {
        throw "update-cadran.sh needs a Linux shell to be tested: install a WSL distribution (wsl --install -d Ubuntu)."
    }
    wsl -d $distribution.Trim() -- bash tests/scripts/update-cadran.tests.sh
    Assert-LastExitCode "update-cadran.sh tests failed."

    # 6. Complete analysis and evaluate Quality Gate
    Write-Step "6. Transmitting analysis to SonarQube and evaluating Quality Gate"
    dotnet sonarscanner end /d:sonar.token="$SonarToken"
    Assert-LastExitCode "SonarQube Quality Gate failed or upload failed."

    Write-Host "`n[OK] All verification checks and SonarQube Quality Gate passed successfully." -ForegroundColor Green
    exit 0
}
catch {
    Write-Host "`n[ERROR] Verification pipeline failed: $_" -ForegroundColor Red
    exit 1
}
