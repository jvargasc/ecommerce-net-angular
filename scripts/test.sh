#!/usr/bin/env bash
# Full build + test for the whole repo: the same script runs locally and in CI (.github/workflows/ci.yml).
#
# Prerequisites:
#   - .NET SDK 9.0+          (dotnet --list-sdks)
#   - Node.js 20.19+ / 22.12+ and npm (Angular 20 requirement)
#   - Google Chrome or Chromium for headless Karma tests (set CHROME_BIN if it is not auto-detected)
#   - Docker engine running, for tests/API.IntegrationTests (Testcontainers starts SQL Server + Redis)
#
# Usage:
#   bash scripts/test.sh                              # everything
#   SKIP_INTEGRATION_TESTS=1 bash scripts/test.sh     # no Docker available: skip integration tests (reported as SKIPPED)
#
# .NET output goes to .artifacts/ (not API/bin), so this works while `dotnet run`/`dotnet watch` holds API/bin locked.
# The Angular production build writes to API/wwwroot, like the deploy workflow.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
ARTIFACTS="$ROOT/.artifacts"
cd "$ROOT"

step() { printf '\n==> %s\n' "$*"; }

step "Restore: .NET packages"
dotnet restore skinet.sln --artifacts-path "$ARTIFACTS"

step "Restore: npm packages (client)"
if [[ -n "${CI:-}" || ! -d client/node_modules ]]; then
  (cd client && npm ci --no-audit --no-fund)
else
  echo "client/node_modules present; skipping npm ci (delete it or set CI=1 to force a clean install)"
fi

step "Build: Angular client (production -> API/wwwroot)"
(cd client && npx ng build --no-progress)

step "Build: .NET solution"
dotnet build skinet.sln --no-restore --artifacts-path "$ARTIFACTS" -nologo

step "Format check: dotnet format --verify-no-changes"
dotnet format skinet.sln --verify-no-changes

step "Lint + format check: Biome (client)"
(cd client && npx biome ci)

step "Unit tests: Angular (Karma, ChromeHeadless)"
(cd client && npx ng test --watch=false --browsers=ChromeHeadless --no-progress)

step "Unit tests: tests/Core.UnitTests"
dotnet test tests/Core.UnitTests/Core.UnitTests.csproj --no-build --artifacts-path "$ARTIFACTS"

step "Integration tests: tests/API.IntegrationTests"
if [[ "${SKIP_INTEGRATION_TESTS:-}" == "1" ]]; then
  echo "SKIPPED: SKIP_INTEGRATION_TESTS=1"
elif ! docker info >/dev/null 2>&1; then
  echo "ERROR: Docker engine is not reachable. Start Docker, or rerun with SKIP_INTEGRATION_TESTS=1." >&2
  exit 1
else
  dotnet test tests/API.IntegrationTests/API.IntegrationTests.csproj --no-build --artifacts-path "$ARTIFACTS"
fi

step "All checks passed"
