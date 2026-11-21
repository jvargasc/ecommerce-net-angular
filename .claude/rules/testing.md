---
paths:
  - "tests/**"
  - "client/src/**/*.spec.ts"
---

# Testing conventions

## Where tests live
- `tests/Core.UnitTests/`: xUnit, pure logic in `Core` (specifications, entity methods). No I/O, no mocks of EF. Mirror the `Core` folder: `Specifications/ProductSpecificationTests.cs` tests `Core/Specifications/ProductSpecification.cs`.
- `tests/API.IntegrationTests/`: xUnit + `WebApplicationFactory<Program>` over real HTTP, with SQL Server and Redis started by Testcontainers (`Infrastructure/ApiFactory.cs`). Group by API area (`Products/`, `Account/`, `Cart/`). Needs Docker running.
- Angular: Jasmine + Karma, `*.spec.ts` next to the file under test in `client/src/app/`.

## Style
- Test class per subject: `<Subject>Tests` (for example `OrderTests`, `ProductsEndpointsTests`).
- Method names: `Subject_Condition_ExpectedResult`, for example `GetProduct_WithUnknownId_Returns404`.
- Arrange / Act / Assert, marked with `// Arrange`, `// Act`, `// Assert` comments.
- `[Theory]` + `[InlineData]` for the same behavior over several inputs.
- Integration tests: put each class in `[Collection(ApiCollection.Name)]` so all share one factory and one set of containers. Tests share the database, so create unique data (`Guid.NewGuid()` in emails/cart ids), and never assert exact totals that other tests can change.
- Assert behavior through HTTP: status codes, then the JSON body. Don't reach into `StoreContext` from integration tests unless the behavior can't be seen over HTTP.
- Angular specs: provide what the component injects (`provideHttpClient()`, `provideHttpClientTesting()`, `provideRouter([])`). Never let a spec make real HTTP calls.

## Running
- Everything (what CI runs): `bash scripts/test.sh` (Windows: `powershell -ExecutionPolicy Bypass -File scripts/test.ps1`).
- One .NET test: `dotnet test tests/Core.UnitTests --artifacts-path .artifacts --filter "FullyQualifiedName~GetTotal_SubtractsDiscount"`.
- One integration class: `dotnet test tests/API.IntegrationTests --artifacts-path .artifacts --filter "FullyQualifiedName~CartEndpointsTests"`.
- Angular, once: `cd client && npx ng test --watch=false --browsers=ChromeHeadless`. For one spec, temporarily use `fdescribe`/`fit`, and remove it before committing.
- Use `--artifacts-path .artifacts` so builds don't collide with a running `dotnet run` that locks `API/bin`.

## Rules
- **When fixing a bug, add a regression test first** that fails without the fix and passes with it. Name it after the behavior, not the ticket.
- New endpoint → at least one integration test for the success path and one for the auth/validation failure path.
- New specification or entity logic in `Core` → unit tests.
- Don't mark tests skipped to get a green run. If a test is wrong, fix it; if the code is wrong, fix the code.
