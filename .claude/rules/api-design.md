---
paths:
  - "API/**"
  - "Core/**"
  - "Infrastructure/**"
---

# API design conventions (taken from the existing code)

## Layout: layered, not feature folders
Backend code is grouped by layer. Keep that for new code; don't restructure existing files.
- `API/Controllers/`: one controller per resource, `<Resource>Controller.cs` (plural resource: `ProductsController`, `OrdersController`).
- `API/DTOs/`: request/response shapes, `<Verb><Thing>Dto.cs` for input (`CreateProductDto`, `RegisterDto`) and `<Thing>Dto.cs` for output. New files use the `Dto` suffix (some older files use `DTO`; leave them).
- `API/Extensions/<Thing>MappingExtensions.cs`: `ToDto()` / `ToEntity()` / `UpdateFromDto()` extension methods. No AutoMapper.
- `API/RequestHelpers/`: filters and helpers (`[Cache]`, `[InvalidateCache]`, `Pagination<T>`).
- `Core/Entities`, `Core/Interfaces` (`I<Thing>Service`, `I<Thing>Repository`), `Core/Specifications` (`<Thing>Specification`, `<Thing>SpecParams`).
- `Infrastructure/Services/<Thing>Service.cs`, `Infrastructure/Data/`, `Infrastructure/Config/<Entity>Configuration.cs` (EF Fluent config).
- New code example, product reviews: `ReviewsController.cs`, `CreateReviewDto.cs`, `ReviewDto.cs`, `ReviewMappingExtensions.cs`, `ReviewSpecification.cs`, `IReviewService.cs` / `ReviewService.cs`. Name files for what they do, never `Endpoint.cs` or `Helper.cs`.

## Controllers
- Inherit `BaseApiController` (it carries `[ApiController]` and `[Route("api/[controller]")]`). Use primary-constructor DI: `public class OrdersController(IUnitOfWork unit) : BaseApiController`.
- Data access goes through `IUnitOfWork` → `unit.Repository<T>()` plus a specification, and `await unit.Complete()` to save. Don't inject `StoreContext` into controllers.
- Lists: return `CreatePagedResult(...)` (response `{ pageIndex, pageSize, count, data }`) with `SpecParams` bound `[FromQuery]`. Page size is capped at 50 by `PaginParams`.
- Route constraints on ids: `[HttpGet("{id:int}")]`.
- Auth: `[Authorize]` for signed-in users, `[Authorize(Roles = "Admin")]` for admin. Auth uses ASP.NET Identity API endpoints mapped under `/api` (`/api/login?useCookies=true`), with cookie auth from the Angular client.
- Cached GETs use `[Cache(seconds)]` (Redis). Writes that change cached data must use `[InvalidateCache("api/<resource>|")]`.

## Status codes and errors (the client's `error-interceptor.ts` depends on these)
- 200 `Ok(dto)`. 201 `CreatedAtAction(nameof(Get...), new { id }, dto)` on create. 204 `NoContent()` on update/delete.
- 400 `BadRequest("Human readable message")` for business-rule failures. The client shows the string in a snackbar.
- 400 validation: DataAnnotations on DTOs (`[Required]`, `[Range]`). `[ApiController]` returns a ProblemDetails `errors` object automatically. For Identity errors use `ModelState.AddModelError(...)` + `return ValidationProblem();`.
- 401/403 from `[Authorize]`; 404 `NotFound()` when an entity is missing (the client navigates to `/not-found`).
- 500: don't catch-and-swallow. `ExceptionMiddleware` turns unhandled exceptions into `ApiErrorResponse { statusCode, message, details }` (stack trace only in Development).
- JSON is camelCase.

## Data
- Schema changes go through EF migrations: `dotnet ef migrations add <Name> -p Infrastructure -s API` (they land in `Infrastructure/Migrations/`). Migrations and seed data are applied automatically on API startup (`Program.cs`).
- Never hand-edit generated migration `*.Designer.cs` files or `StoreContextModelSnapshot.cs`.
- Secrets (`StripeSettings:*`) come from configuration: gitignored `API/appsettings.json` or environment variables. Never hard-code keys.
