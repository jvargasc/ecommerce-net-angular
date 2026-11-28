---
name: verify
description: Run the project's full verification (restore, Angular + .NET build, dotnet format check, Angular unit tests, .NET unit tests, HTTP+DB integration tests) and report the results. Use before saying a task is done, before proposing a commit, or when asked to "verify", "check everything" or "run the tests".
---

# Verify

The single source of truth is `scripts/test.sh` (the same script CI runs). Prefer running it whole:

```bash
bash scripts/test.sh
```

On Windows without Git Bash: `powershell -ExecutionPolicy Bypass -File scripts/test.ps1`.

## Before you run
- Integration tests need Docker. Check with `docker info`. If it's not running, ask the user to start Docker Desktop. Only if they can't, run with `SKIP_INTEGRATION_TESTS=1` and report the integration step as **skipped (Docker unavailable)**, not passed.
- A running `dotnet run` / `dotnet watch` for API is fine: .NET output goes to `.artifacts/`, not `API/bin`.

## Steps the script runs, and what counts as a pass

| # | Step | Command | Pass when |
|---|------|---------|-----------|
| 1 | Restore .NET | `dotnet restore skinet.sln --artifacts-path .artifacts` | exit 0 |
| 2 | Restore npm | `npm ci` in `client/` (skipped locally if `node_modules` exists) | exit 0 |
| 3 | Build client | `npx ng build` in `client/` (production, writes `API/wwwroot`) | exit 0, no budget **errors** (budget warnings are allowed) |
| 4 | Build .NET | `dotnet build skinet.sln --no-restore --artifacts-path .artifacts` | exit 0, `0 Error(s)`. Existing nullable warnings are allowed. Don't add new warnings in files you touched |
| 5 | Format check | `dotnet format skinet.sln --verify-no-changes` | exit 0. If it fails, run `dotnet format skinet.sln` and re-run |
| 6 | Client lint + format | `npx biome ci` in `client/` | exit 0 (warnings/infos allowed). If it fails, run `npx biome check --write` in `client/` and re-run |
| 7 | Angular unit tests | `npx ng test --watch=false --browsers=ChromeHeadless` | `TOTAL: N SUCCESS`, 0 failed |
| 8 | .NET unit tests | `dotnet test tests/Core.UnitTests --no-build --artifacts-path .artifacts` | `Failed: 0`, Total > 0 |
| 9 | Integration tests | `dotnet test tests/API.IntegrationTests --no-build --artifacts-path .artifacts` | `Failed: 0`, Total > 0 |

The script stops at the first failing step (`set -euo pipefail`) and exits non-zero. The last line `==> All checks passed` means steps 1–9 all passed.

If something fails, fix the cause and re-run the whole script. To iterate faster, re-run only the failing command from the table, then finish with a full run.

## Report back
Always end with a short summary like this. Never say "done" without it:

```
Verification (bash scripts/test.sh) — PASSED | FAILED at step N
- Client build:        ok
- .NET build:          ok (0 errors, N warnings)
- Format check:        ok
- Biome (client):      ok
- Angular tests:       2/2 passed
- Core.UnitTests:      14/14 passed
- API.IntegrationTests: 10/10 passed   (or: SKIPPED — Docker not running)
Skipped/not covered: <anything skipped and why>
```

Include the actual numbers from the output, the exact failing error lines if any, and anything you could not run.
