# Shared settings for the pre-commit checks (sourced by lib.sh). Paths are relative to the repo root,
# which is where git runs hooks from.

# Angular client
FRONTEND_DIR="client"

# .NET: the projects sit at the repo root, not under one backend/ folder.
BACKEND_RE='^(API|Core|Infrastructure|tests)/'
BACKEND_SLN="skinet.sln"
ARTIFACTS=".artifacts"                      # every dotnet build/test uses --artifacts-path (CLAUDE.md)

# Coverage gate (Phase 6): blocking, on touched files.
COVERAGE_MIN=80
FE_COVERAGE_SUMMARY="client/coverage-staged/coverage-summary.json"
BE_COVERAGE_DIR=".coverage-staged"
# Files with no logic to test: exempt from the "needs a related test" rule (extended regex).
COVERAGE_EXCLUDE_RE='(/models/|/DTOs/|/environments/|routes\.ts$|/main\.ts$|/app\.config\.ts$|^API/Program\.cs$|^Infrastructure/Migrations/|\.Designer\.cs$)'
