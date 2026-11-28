# Skinet

An e-commerce store: an ASP.NET Core 9 Web API with an Angular 20 client.

| Part | Tech |
|------|------|
| `API/` | ASP.NET Core 9 controllers, ASP.NET Identity (cookie auth), SignalR, serves the built client from `wwwroot` |
| `Infrastructure/` | EF Core 9 (SQL Server), Redis (cart + response cache), Stripe |
| `Core/` | Entities, interfaces, specifications |
| `client/` | Angular 20, Angular Material, Tailwind CSS, Jasmine/Karma |
| `tests/` | `Core.UnitTests` (xUnit) and `API.IntegrationTests` (xUnit + WebApplicationFactory + Testcontainers) |

## Live demo

**https://skinet-course-fcf0avekfsg6cjhr.westcentralus-01.azurewebsites.net/**

- Hosted on Azure App Service. Every push to `master` is built and deployed by GitHub Actions (`.github/workflows/master_skinet-course.yml`).
- The first request after a quiet period can take a few seconds while the app wakes up.
- Payments run in **Stripe test mode**: no real money moves. Register any account, then pay with the test card `4242 4242 4242 4242`, any future expiry date and any CVC.
- It's a demo: don't enter real personal details.

### Why the seeded admin user stays in

On startup, `Infrastructure/Data/StoreContextSeed.cs` creates an admin account in every environment, including the live demo. That's a deliberate choice for this course project:
- **The admin features are part of what the demo shows.** The admin pages (all orders, refunds) need an admin account. Seeding it keeps the deployed app working right after a fresh database, with no manual setup step.
- **There's nothing real to protect.** The live database holds only seed products and demo orders. Payments run in Stripe test mode, so an admin refund moves no real money.
- **The risk is known and accepted.** The account's details are in the source code, so anyone who reads the repo can sign in as admin on the live demo. The worst case is changes to demo data, which the seed recreates on a fresh database.

A real store would not do this. It would create the first admin from configuration (an App Service setting or Key Vault secret), or only in Development, and require a password change on first sign-in.

## Screenshots

| Home | Shop |
|------|------|
| ![Home page with the SkiNet hero banner](docs/screenshots/home.png) | ![Shop page: product grid with search, filters, sorting and paging](docs/screenshots/shop.png) |

| Product details | Cart |
|-----------------|------|
| ![Product details page with price, quantity and Add to cart](docs/screenshots/product-details.png) | ![Cart with two items, order summary and voucher code](docs/screenshots/cart.png) |

## Prerequisites

| Tool | Version | Check |
|------|---------|-------|
| .NET SDK | 9.0 or later (projects target `net9.0`) | `dotnet --list-sdks` |
| Node.js | 20.19+ or 22.12+ (Angular 20), npm 10+ | `node -v` |
| Docker | Docker Desktop / Engine with Compose v2 | `docker compose version` |
| Google Chrome | any recent version (headless Angular tests) | |
| EF Core CLI | 9.x, only needed to create migrations | `dotnet tool install --global dotnet-ef --version 9.*` |
| Stripe account | test-mode keys, only needed for checkout | |

Bash scripts run in Git Bash on Windows. Windows-native alternatives are given where they differ.

## 1. Clone and configure

```bash
git clone <repo-url> && cd ecommerce-net-angular
cp .env.example .env        # then edit .env with your real values (it is gitignored)
```

The API reads configuration from `API/appsettings.json` (gitignored, so not in a fresh clone), then `API/appsettings.Development.json` (committed, has the local SQL Server/Redis connection strings), then environment variables. The names in `.env` use the environment-variable form (`StripeSettings__SecretKey` = `StripeSettings:SecretKey`). ASP.NET Core does not read `.env` files by itself, so load it into the shell before `dotnet run`:

```bash
set -a; source .env; set +a                     # bash
```
```powershell
Get-Content .env | Where-Object { $_ -match '^\s*[^#].*=' } | ForEach-Object { $n, $v = $_ -split '=', 2; Set-Item "env:$n" $v.Trim("'") }   # PowerShell
```

You can instead put the same keys in `API/appsettings.json` (`"StripeSettings": { "PublishableKey": "...", "SecretKey": "...", "WhSecret": "..." }`). The Stripe publishable key must also match `stripePublickey` in `client/src/environments/environment*.ts`.

Without Stripe keys, everything except payment and coupon endpoints still runs, and all tests pass.

## 2. Start local dependencies

```bash
docker compose up -d        # SQL Server 2022 on :1433, Redis on :6379
docker compose ps
```

The SQL Server SA password is set in `docker-compose.yml`, and it must match `ConnectionStrings:DefaultConnection`.

**Migrations and seed data run automatically** when the API starts (`Program.cs` calls `Database.MigrateAsync()` and `StoreContextSeed.SeedAsync`, which loads `Infrastructure/Data/SeedData/*.json` and creates an `admin@test.com` admin user). To add a migration:

```bash
dotnet ef migrations add <Name> -p Infrastructure -s API
dotnet ef migrations list -p Infrastructure -s API
```

## 3. Install, build and run

```bash
cd client && npm ci && npx ng build && cd ..     # production build into API/wwwroot
dotnet run --project API                         # https://localhost:5001 (API + built client)
```

`npm ci` in `client/` also installs the git pre-commit hook (Husky, `client/.husky/pre-commit`). On every commit it checks only the staged files:
- Client `.ts/.js/.json`: Biome format + lint (`client/biome.json`). Fix with `cd client && npm run format`.
- `.cs` files: `dotnet format --verify-no-changes` (rules in the root `.editorconfig`). Fix with `dotnet format skinet.sln --include <file>`.

The checks live in `scripts/precommit/` (settings in `config.sh`). Run them by hand with `sh scripts/precommit/pre-commit.sh`. `git commit --no-verify` skips them, but CI runs the same checks on the whole repo.

To work on the client with live reload, run `cd client && npx ng serve` (https://localhost:4200, uses the certificate in `client/ssl/`) while the API is running.

## 4. Test

One command runs everything CI runs: restore, client build, .NET build, `dotnet format` check, Biome check, Angular unit tests, .NET unit tests and integration tests.

```bash
bash scripts/test.sh                                  # Docker must be running for integration tests
SKIP_INTEGRATION_TESTS=1 bash scripts/test.sh         # without Docker (integration tests reported as SKIPPED)
```
```powershell
powershell -ExecutionPolicy Bypass -File scripts/test.ps1
```

Individual suites:

```bash
dotnet test tests/Core.UnitTests --artifacts-path .artifacts
dotnet test tests/API.IntegrationTests --artifacts-path .artifacts   # starts SQL Server + Redis containers itself
cd client && npx ng test --watch=false --browsers=ChromeHeadless
dotnet format skinet.sln --verify-no-changes                           # format check (drop the flag to fix)
cd client && npx biome ci                                              # client lint + format check (npm run format to fix)
```

The integration tests don't use your `docker compose` database. Testcontainers starts throwaway containers and removes them afterwards.

`--artifacts-path .artifacts` sends .NET build output to `.artifacts/` instead of `API/bin`, so builds and tests work while `dotnet run` is running.

## CI / deployment

- `.github/workflows/ci.yml` runs `bash scripts/test.sh` on every pull request and on pushes to `master`.
- `.github/workflows/master_skinet-course.yml` builds and deploys `master` to Azure App Service.

## Working with Claude Code

See `CLAUDE.md`, `.claude/rules/` and the `/verify` skill in `.claude/skills/verify/`.
