# CLAUDE.md

Skinet: an e-commerce course project. ASP.NET Core 9 Web API (`API/` → `Infrastructure/` → `Core/`, solution `skinet.sln`) with EF Core 9 on SQL Server, Redis (cart + response cache), ASP.NET Identity (cookie auth via Identity API endpoints under `/api`), Stripe payments and a SignalR hub (`/hub/notifications`). The Angular 20 client (`client/`, standalone components, Angular Material + Tailwind, Jasmine/Karma) builds into `API/wwwroot`, and the API serves it in production. SQL Server and Redis run locally with `docker compose`. Setup from a fresh clone is in `README.md`.

## Commands (run from the repo root; verified)
- Everything, same as CI: `bash scripts/test.sh` (Windows: `powershell -ExecutionPolicy Bypass -File scripts/test.ps1`). Without Docker: `SKIP_INTEGRATION_TESTS=1 bash scripts/test.sh`
- Fast compile check: `bash scripts/build.sh [dotnet|client]`
- Build .NET: `dotnet build skinet.sln --artifacts-path .artifacts`
- Build client: `cd client && npx ng build` (production, writes `API/wwwroot`)
- Run: `docker compose up -d`, then `cd client && npx ng build`, then `dotnet run --project API` (https://localhost:5001). Client dev server: `cd client && npx ng serve` (https://localhost:4200)
- Unit tests: `dotnet test tests/Core.UnitTests --artifacts-path .artifacts` and `cd client && npx ng test --watch=false --browsers=ChromeHeadless`
- Integration tests (need Docker): `dotnet test tests/API.IntegrationTests --artifacts-path .artifacts`
- Format / lint: `dotnet format skinet.sln` (check only: `--verify-no-changes`; rules in the root `.editorconfig`). Client: `cd client && npx biome check --write` (check only: `npx biome ci`; config `client/biome.json`). The Prettier config in `client/package.json` is editor-only (Prettier isn't installed); Biome is the source of truth.
- Pre-commit hook: Husky (`client/.husky/pre-commit`, installed by `npm ci` in `client/`) runs `scripts/precommit/pre-commit.sh` on staged files. Run it by hand: `sh scripts/precommit/pre-commit.sh`. Settings: `scripts/precommit/config.sh`.
- Migration: `dotnet ef migrations add <Name> -p Infrastructure -s API`. List: `dotnet ef migrations list -p Infrastructure -s API`

## Constraints
- The .NET SDK is pinned to 9.0.x by `global.json` (rollForward `latestFeature`), matching CI.
- Use `--artifacts-path .artifacts` for builds and tests. A running `dotnet run` locks `API/bin`, and a plain `dotnet build` then fails with MSB3027.
- Restart order when running the app: build Angular into `API/wwwroot` first, then build/run .NET, then wait for startup (migrations + seed run on boot).
- Don't hand-edit generated EF migrations, `*.Designer.cs` or `StoreContextModelSnapshot.cs`. Add a new migration instead.
- `API/appsettings.json` is gitignored and holds the Stripe keys. Never print or commit it, or `.env`. Use `.env.example` for new setting names.
- `client/src/environments/*.ts` `stripePublickey` must match the API's `StripeSettings:PublishableKey`.
- `API/wwwroot` is build output (gitignored). Don't edit it.
- Branch `master` deploys to Azure (`.github/workflows/master_skinet-course.yml`). `ci.yml` runs `scripts/test.sh` on PRs and pushes to `master`.
- Don't add NuGet/npm packages, or delete files, without asking.
- Don't add `Co-Authored-By` or "Generated with Claude Code" lines to commits or PRs.

## Code organisation (for new code)
- Backend is layered, not feature-based. Naming and placement are in `.claude/rules/api-design.md`.
- Client is feature-based: `client/src/app/features/<feature>/<name>/<name>.component.ts`, with cross-cutting code in `core/` (services `*.service.ts`, guards, interceptors), `shared/` (components, models, pipes, directives) and `layout/`. Name files for what they do (`checkout-review.component.ts`).

## More guidance
- `.claude/rules/testing.md`: test conventions (loads for test files).
- `.claude/rules/api-design.md`: endpoints, DTOs, status codes (loads for backend files).
- `.claude/skills/verify/`: `/verify` runs full verification. Use it before saying a task is done.
- Hook: after every Edit/Write, `scripts/hooks/post-edit-check.sh` compile-checks the edited .NET or client code. Fix what it reports.
