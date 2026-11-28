# Full build + test for the whole repo (Windows PowerShell twin of scripts/test.sh; keep the two in sync).
#
# Prerequisites:
#   - .NET SDK 9.0+          (dotnet --list-sdks)
#   - Node.js 20.19+ / 22.12+ and npm (Angular 20 requirement)
#   - Google Chrome for headless Karma tests (set $env:CHROME_BIN if it is not auto-detected)
#   - Docker Desktop running, for tests/API.IntegrationTests (Testcontainers starts SQL Server + Redis)
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File scripts/test.ps1
#   $env:SKIP_INTEGRATION_TESTS = '1'; powershell -ExecutionPolicy Bypass -File scripts/test.ps1
#
# .NET output goes to .artifacts/ (not API/bin), so this works while `dotnet run`/`dotnet watch` holds API/bin locked.
$ErrorActionPreference = 'Stop'

$Root = Split-Path -Parent $PSScriptRoot
$Artifacts = Join-Path $Root '.artifacts'
$Client = Join-Path $Root 'client'
Set-Location $Root

function Invoke-Step {
    param([string]$Name, [scriptblock]$Command, [string]$WorkDir = $Root)
    Write-Host "`n==> $Name"
    Push-Location $WorkDir
    try {
        & $Command
        if ($LASTEXITCODE -ne 0) { throw "Step failed (exit $LASTEXITCODE): $Name" }
    }
    finally { Pop-Location }
}

Invoke-Step 'Restore: .NET packages' { dotnet restore skinet.sln --artifacts-path $Artifacts }

if ($env:CI -or -not (Test-Path (Join-Path $Client 'node_modules'))) {
    Invoke-Step 'Restore: npm packages (client)' { npm ci --no-audit --no-fund } $Client
}
else {
    Write-Host "`n==> Restore: npm packages (client)`nclient/node_modules present; skipping npm ci"
}

Invoke-Step 'Build: Angular client (production -> API/wwwroot)' { npx ng build --no-progress } $Client
Invoke-Step 'Build: .NET solution' { dotnet build skinet.sln --no-restore --artifacts-path $Artifacts -nologo }
Invoke-Step 'Format check: dotnet format --verify-no-changes' { dotnet format skinet.sln --verify-no-changes }
Invoke-Step 'Lint + format check: Biome (client)' { npx biome ci } $Client
Invoke-Step 'Unit tests: Angular (Karma, ChromeHeadless)' { npx ng test --watch=false --browsers=ChromeHeadless --no-progress } $Client
Invoke-Step 'Unit tests: tests/Core.UnitTests' { dotnet test tests/Core.UnitTests/Core.UnitTests.csproj --no-build --artifacts-path $Artifacts }

Write-Host "`n==> Integration tests: tests/API.IntegrationTests"
if ($env:SKIP_INTEGRATION_TESTS -eq '1') {
    Write-Host 'SKIPPED: SKIP_INTEGRATION_TESTS=1'
}
else {
    docker info *> $null
    if ($LASTEXITCODE -ne 0) { throw 'Docker engine is not reachable. Start Docker Desktop, or set $env:SKIP_INTEGRATION_TESTS = "1".' }
    dotnet test tests/API.IntegrationTests/API.IntegrationTests.csproj --no-build --artifacts-path $Artifacts
    if ($LASTEXITCODE -ne 0) { throw "Step failed (exit $LASTEXITCODE): Integration tests" }
}

Write-Host "`n==> All checks passed"
