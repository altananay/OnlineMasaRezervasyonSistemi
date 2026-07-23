# CLAUDE.md

Behavioral guidelines to reduce common LLM coding mistakes. Merge with project-specific instructions as needed.

**Tradeoff:** These guidelines bias toward caution over speed. For trivial tasks, use judgment.

## 1. Think Before Coding

**Don't assume. Don't hide confusion. Surface tradeoffs.**

Before implementing:
- State your assumptions explicitly. If uncertain, ask.
- If multiple interpretations exist, present them - don't pick silently.
- If a simpler approach exists, say so. Push back when warranted.
- If something is unclear, stop. Name what's confusing. Ask.

## 2. Simplicity First

**Minimum code that solves the problem. Nothing speculative.**

- No features beyond what was asked.
- No abstractions for single-use code.
- No "flexibility" or "configurability" that wasn't requested.
- No error handling for impossible scenarios.
- If you write 200 lines and it could be 50, rewrite it.

Ask yourself: "Would a senior engineer say this is overcomplicated?" If yes, simplify.

## 3. Surgical Changes

**Touch only what you must. Clean up only your own mess.**

When editing existing code:
- Don't "improve" adjacent code, comments, or formatting.
- Don't refactor things that aren't broken.
- Match existing style, even if you'd do it differently.
- If you notice unrelated dead code, mention it - don't delete it.

When your changes create orphans:
- Remove imports/variables/functions that YOUR changes made unused.
- Don't remove pre-existing dead code unless asked.

The test: Every changed line should trace directly to the user's request.

## 4. Goal-Driven Execution

**Define success criteria. Loop until verified.**

Transform tasks into verifiable goals:
- "Add validation" → "Write tests for invalid inputs, then make them pass"
- "Fix the bug" → "Write a test that reproduces it, then make it pass"
- "Refactor X" → "Ensure tests pass before and after"

For multi-step tasks, state a brief plan:
```
1. [Step] → verify: [check]
2. [Step] → verify: [check]
3. [Step] → verify: [check]
```

Strong success criteria let you loop independently. Weak criteria ("make it work") require constant clarification.

---

**These guidelines are working if:** fewer unnecessary changes in diffs, fewer rewrites due to overcomplication, and clarifying questions come before implementation rather than after mistakes.

# CLAUDE.md — Project Standards

> This file is read automatically by Claude Code at the start of every session.
> It is the single source of truth for how Claude should behave in this codebase.
> Keep it honest. Keep it short. Every line should earn its place.

---

## 1) Project Overview

**OnlineMasaRezervasyonSistemi** — an internal ASP.NET Core MVC app for reserving office desks. A user books a table in an office for a date/time range; bookings render on a Microsoft Teams–style weekly calendar.

Stack: **.NET 10.0**, ASP.NET Core MVC (Razor views, no Web API/minimal API endpoints), **EF Core 10.0.10** Code First against **SQL Server 2022 in Docker**, **FluentValidation 12.1.x**, **JWT** authentication (access + refresh, carried in HttpOnly cookies), **xUnit v3 + NSubstitute + Shouldly** tests, **Bootstrap 5.3 + FullCalendar 6** front end (vendored under `WebUI/wwwroot/vendor`, no CDN, no jQuery), **tr-TR/en-US** localization.

Domain naming is **English throughout** — the codebase was translated from Turkish in the .NET 10 modernization. `Table` (desk), `Office`, `Department`, `Reservation`, `ReservationParticipant`, `User`, `Status`, `Role`, `RefreshToken`. User-facing text is localized; identifiers are not.

## 2) Philosophy

1. **Write simple, unabstracted code.** This is a classic N-layer app, not Clean/Hexagonal Architecture — don't introduce ports/adapters, mediators, or CQRS unless explicitly asked.
2. **Explicit over implicit.** Controllers call services, services call DALs. Don't hide this behind new indirection.
3. **No premature optimization.** Build the simplest thing that works for this layer count and this traffic profile (internal tool).
4. **Small diffs.** Change only what needs to change.
5. **Readability is king.** A junior engineer should be able to trace a request from `WebUI/Controllers` → `Business/Concrete` → `DataAccess/Concrete/EntityFramework` linearly.
6. **Focus on the data.** Understand `Entity/Concrete` and the `IEntityTypeConfiguration` classes before touching logic.
7. **Light dependencies.** Don't add a NuGet package for something 20 lines of BCL code can do (password hashing is a worked example — PBKDF2 via `Rfc2898DeriveBytes`, no third-party library).

---

## 3) Non-Negotiables

If any item below is violated, the change is invalid.

1. No secrets in code, tests, logs, or docs. Connection strings, `Jwt:SigningKey` and seed passwords come from the gitignored `.env` (development) or environment variables (production) only.
2. No unvalidated external input reaches `Business/Concrete` managers.
3. No schema change to `Entity/Concrete` without a matching EF Core migration.
4. No layer-boundary violations (see §7).
5. No TODO placeholders in shipped code.
6. No silent test skips.
7. No untyped escape hatches (`dynamic`, `object`) without a justification comment.
8. No dependency additions without rationale, and versions go in `Directory.Packages.props`.
9. Password material (`PasswordHash`, `PasswordSalt`, `TokenVersion`) is never model-bound from a form.

---

## 4) Commands

Single solution (`OnlineMasaRezervasyon.sln`), 5 source projects + 3 test projects. SDK is pinned by `global.json`; shared MSBuild properties live in `Directory.Build.props`; package versions in `Directory.Packages.props` (Central Package Management — `PackageReference` entries carry **no** `Version` attribute).

```bash
# Restore + build everything
dotnet build OnlineMasaRezervasyon.sln

# Run all tests
dotnet test

# Start SQL Server (needs .env — copy from .env.example)
docker compose up -d

# Apply migrations
dotnet ef database update --project DataAccess --startup-project WebUI

# Add a migration
dotnet ef migrations add <Name> --project DataAccess --startup-project WebUI

# Run the web app
dotnet run --project WebUI

# Watch mode
dotnet watch run --project WebUI

# Publish
dotnet publish WebUI -c Release -o ./publish
```

First-time setup is one step: copy `.env.example` to `.env` and set `MSSQL_SA_PASSWORD`. See `README.md` for the details and the dev certificate.

---

## 5) Working Agreement

### Before changing code

- Read the existing Abstract/Concrete pair for the feature (`ITableService`/`TableManager`, `ITableDal`/`EfTableDal`) before adding a new one.
- Check `DataAccess/Concrete/EntityFramework/Configurations/` for constraints, indexes and seed data before assuming a column shape.
- Prefer editing existing layers over creating new ones.
- If multiple plausible implementations exist, match the pattern already used by sibling managers/DALs.

### While changing code

- Keep edits minimal and localized.
- Keep `Abstract` interfaces stable unless the change requires a new member.
- Add short intent comments only where logic is genuinely non-obvious.

### After changing code

- Run `dotnet build` — the solution builds with **zero warnings**; keep it that way.
- Run `dotnet test` — all tests must pass.
- If a business rule or validator changed, add/adjust its test.
- If an entity changed, generate a migration.
- Ensure commit-ready state: no debug leftovers, no dead code.

---

## 6) Code Style

### Formatting

- Standard C# conventions (4-space indentation, braces on their own line — this is the existing style, don't switch to same-line braces).
- `using` order: BCL (`System.*`) → third-party (`Microsoft.*`, `FluentValidation`) → project namespaces (`Core.*`, `Entity.*`, `DataAccess.*`, `Business.*`, `WebUI.*`).
- Match the surrounding file.

### Naming

- **Files/Classes**: PascalCase (`TableManager.cs`, `EfTableDal.cs`).
- **Interfaces**: `I` prefix.
- **Business layer**: interface in `Business/Abstract` suffixed `Service` (`ITableService`); implementation in `Business/Concrete` suffixed `Manager` (`TableManager`).
- **Data access**: interface in `DataAccess/Abstract` suffixed `Dal`; EF implementation prefixed `Ef` (`EfTableDal`).
- **Validators** (`Business/ValidationRules`): suffix `Validator`, extend `AbstractValidator<T>`.
- **DTOs** (`Entity/DTOs`): suffix `Dto`, implement `Core.Entities.IDto`. Used for both read projections (`TableDto`, `ReservationDto`) and write requests (`ReservationRequestDto`, `RegisterDto`).
- **Controllers**: resource controllers are **plural** (`TablesController`, `ReservationsController`); non-resource ones stay singular (`AccountController`, `HomeController`, `ProfileController`, `CalendarController`, `CultureController`).
- **Actions**: `Index`, `Inactive`, `Create`, `Edit`, `Delete` (soft), `Restore`.
- **Private fields**: `_camelCase` everywhere, including controllers.
- **Database**: English plural table names (`Tables`, `Offices`, `Reservations`), set explicitly via `ToTable` in the configuration classes.

### Namespace caution

`Business.Options` was deliberately renamed to **`Business.Configuration`** — the former collided with the `Microsoft.Extensions.Options.Options` static class inside any `Business.*` namespace. Don't reintroduce it.

---

## 7) Layering (N-Layer, one-way dependency)

```
Core  ←  Entity  ←  DataAccess  ←  Business  ←  WebUI
```

Project references follow the chain transitively; `WebUI` only references `Business` directly.

- **`Core`** — framework-agnostic contracts and cross-cutting infrastructure: `Entities/` (`IEntity` with `int Id`, `ISoftDeletable`, `IDto`), `DataAccess/` (`IEntityRepository<T>`, `EfEntityRepositoryBase<TEntity,TContext>`), `Security/Hashing/` (PBKDF2), `Security/Jwt/` (`ITokenHelper`, `JwtTokenHelper`, `JwtOptions`). **Core must not reference `Entity`** — `TokenSubject` carries primitives for exactly this reason.
- **`Entity`** — plain classes only. `Concrete/` EF-mapped domain entities with navigation properties, `DTOs/` projections and request shapes. No behavior, no EF attributes (mapping is Fluent API only).
- **`DataAccess`** — `Abstract/` DAL interfaces, `Concrete/EntityFramework/` implementations, `Configurations/` `IEntityTypeConfiguration<T>` classes (constraints, indexes, `HasData` seeds), `Migrations/`, `ReservationDbContext`, `ReservationDbContextFactory` (design-time only). Custom queries and DTO projections live here.
- **`Business`** — `Abstract/` service interfaces, `Concrete/` managers, `ValidationRules/`, `Exceptions/`, `Configuration/`, `Resources/`. No EF/SQL-specific code — managers only call `DataAccess.Abstract` interfaces.
- **`WebUI`** — controllers, Razor views, ViewComponents, `Authorization/` (policies and handlers), `Security/` (`AuthCookieManager`, `JwtRefreshMiddleware`), `Extensions/` (DI registration, claims helpers, seeding), `Infrastructure/` (`GlobalExceptionHandler`), `Resources/` (UI strings), `Program.cs`.

### Wiring pattern

**Everything is constructor-injected.** `Program.cs` registers every `I*Dal`/`I*Service` pair via `AddDataAccess`/`AddBusiness` in `WebUI/Extensions/ServiceCollectionExtensions.cs`. `EfEntityRepositoryBase` receives its `DbContext` from DI and must never construct or dispose one. `ReservationDbContext` has no `OnConfiguring` — the provider and connection string come from `AddDbContext`.

### Boundary Rules

- `Business/Concrete` managers depend only on `DataAccess/Abstract` interfaces.
- `Core` stays free of `Entity` and of ASP.NET Core packages.
- `Business` must not reference EF Core or ASP.NET Core types.
- Custom EF query logic (projections, joins, `ExecuteUpdate`) belongs in `Ef*Dal.cs`.
- FluentValidation validators live in `Business/ValidationRules` and are **invoked explicitly** by controllers through `AppController.ValidateAsync`. There is no automatic validation pipeline — a new mutating action that forgets this call silently skips validation.

---

## 8) Error Handling

- `Business/Exceptions/` holds `BusinessException` (base), `NotFoundException`, `ConflictException`, `AuthenticationFailedException`. Each carries an optional `MessageKey` resolved against `Business/Resources/Messages.resx` so the message is localized at display time.
- Controllers catch `BusinessException` in mutating actions and call `AppController.AddBusinessError`, which puts the localized text into `ModelState` so the form re-renders with it.
- Anything uncaught reaches `GlobalExceptionHandler` (`IExceptionHandler`), which logs — business failures at warning without a stack trace, defects at error — and hands off to `UseExceptionHandler("/Home/Error")`.
- `UseStatusCodePagesWithReExecute` renders the themed error page for 404/403.

---

## 9) Testing

Three test projects under `tests/`, all on **xUnit v3 + Shouldly**, with **NSubstitute** where mocking is needed. `xUnit1051` is suppressed per project with a documented reason.

- **`tests/Business.Tests`** — manager logic with mocked `*Dal` interfaces, the three reservation rules, the full auth flow (hashing round-trip, JWT claims, refresh rotation, reuse detection, token-version invalidation), every validator, and resource resolution in both cultures. Use `FixedTimeProvider` rather than real clocks — managers and validators take `TimeProvider`.
- **`tests/DataAccess.Tests`** — `Ef*Dal` query shapes against **SQLite in-memory** (`SqliteTestFixture`), not the InMemory provider, so the LINQ is actually translated to SQL. The overlap query's boundary behaviour is covered here.
- **`tests/WebUI.Tests`** — authorization handlers, claims helpers, auth cookie behaviour, controller actions with mocked services.

When you add a business rule, add its boundary cases. When you add a DAL query, test it against SQLite.

---

## 10) Security

- **Secrets** never live in `appsettings.json`. In development they come from the gitignored `.env` at the repo root, loaded by `DotEnvExtensions.AddRepositoryDotEnv` (Development only) — the same file docker-compose reads, so the database password exists in exactly one place. The connection string is derived from `MSSQL_SA_PASSWORD`; `JWT_SIGNING_KEY`, `SEED_ADMIN_EMAIL` and `SEED_ADMIN_PASSWORD` map to their configuration keys, and any `A__B` entry maps to `A:B`. Real environment variables are re-applied afterwards so they always win. In production only environment variables are read, and startup fails fast if the connection string is missing or the signing key is shorter than 32 characters. Development tolerates a missing signing key by generating a per-run one — never do that outside Development.
- **Authentication**: JWT access (15 min) + refresh (7 days) tokens in HttpOnly/Secure/SameSite=Strict cookies. `JwtBearerEvents.OnMessageReceived` reads the cookie; `OnTokenValidated` compares the `token_version` claim against the database so revoked sessions stop working before the access token expires. `JwtRefreshMiddleware` performs the silent refresh and must stay **before** `UseAuthentication()`.
- **Refresh rotation with reuse detection**: replaying an already-rotated token revokes every session of that user and bumps `TokenVersion`.
- **Passwords**: PBKDF2-HMAC-SHA256, 210,000 iterations, 128-bit salt, 256-bit hash. Never log or bind them.
- **Authorization**: `[Authorize(Roles = Role.Admin)]` on `Tables`/`Offices`/`Departments`/`Users`; `[Authorize]` on `Calendar`/`Reservations`/`Profile`/`Home`; the `ReservationOwner` policy (`ReservationOwnerHandler`) for per-record access. Never put `[AllowAnonymous]` on a controller class that also has `[Authorize]` actions — it silently wins (analyzer ASP0026).
- **Anti-forgery**: every mutating action carries `[ValidateAntiForgeryToken]`.
- EF Core parameterizes LINQ queries — never build SQL by string concatenation.
- PII: `User.Email`/`PhoneNumber` — don't log whole entity objects.

---

## 11) Dependencies

Versions are centralized in `Directory.Packages.props`. `PackageReference` items in `.csproj` files must not carry a `Version` attribute.

| Purpose | Package | Version | Referenced by |
|---|---|---|---|
| ORM | `Microsoft.EntityFrameworkCore` | 10.0.10 | Core, DataAccess |
| ORM (provider) | `Microsoft.EntityFrameworkCore.SqlServer` | 10.0.10 | DataAccess |
| Migrations tooling | `Microsoft.EntityFrameworkCore.Design` | 10.0.10 | DataAccess (`PrivateAssets=all`) |
| Validation | `FluentValidation` | 12.1.1 | Business, WebUI |
| Validation DI | `FluentValidation.DependencyInjectionExtensions` | 12.1.1 | WebUI |
| Options | `Microsoft.Extensions.Options` | 10.0.10 | Core, Business |
| Auth | `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.10 | WebUI |
| JWT | `Microsoft.IdentityModel.JsonWebTokens` | 8.21.0 | Core |
| Test | `xunit.v3` / `xunit.runner.visualstudio` / `Microsoft.NET.Test.Sdk` | 3.2.2 / 3.1.5 / 18.8.1 | tests |
| Mocking / assertions | `NSubstitute` / `Shouldly` | 6.0.0 / 4.3.0 | tests |
| SQLite (tests only) | `Microsoft.EntityFrameworkCore.Sqlite` + `SQLitePCLRaw.bundle_e_sqlite3` | 10.0.10 / 3.0.4 | DataAccess.Tests |

`SQLitePCLRaw.bundle_e_sqlite3` is pinned above the transitive 2.1.11 that carries advisory GHSA-2m69-gcr7-jv3q.

**Dropped in the modernization** (don't reintroduce): `FluentValidation.AspNetCore` (maintenance-only; auto-validation was removed in FV 11), `Microsoft.VisualStudio.Web.CodeGeneration.Design` (unused), jQuery, the Argon admin theme.

Before adding a package:
1. Confirm no BCL/existing-package solution exists.
2. Pin the exact version in `Directory.Packages.props`.
3. Add it to the correct project only — respect §7.
4. Record a one-line rationale in the commit description.

---

## 12) Front End

- No build step, no Node. Assets are vendored under `WebUI/wwwroot/vendor/` and served locally: Bootstrap 5.3.8, Bootstrap Icons 1.13.1, FullCalendar 6.1.19, Tom Select 2.4.3.
- No jQuery. Use `fetch` and plain DOM APIs; shared helpers are in `wwwroot/js/site.js`.
- Theme lives in `wwwroot/css/site.css` (Teams-style dark, layered on Bootstrap's `data-bs-theme="dark"`). Prefer Bootstrap utilities over new CSS.
- Two layouts: `_Layout.cshtml` (signed-in shell) and `_AuthLayout.cshtml` (login/register/error).
- Localization in views: `@T("Key")` via `@using static WebUI.Resources.Ui` in `_ViewImports.cshtml`. Add new keys to **both** `Resources/UiText.resx` and `Resources/UiText.tr.resx`.
- `@StatusName(...)` and `@StatusColor(...)` render reservation statuses consistently.

---

## 13) AI Interaction Rules

- **Stop and think.** Trace the request through the actual layer chain (`WebUI` → `Business` → `DataAccess` → `Entity`) before changing anything.
- **Do not invent features.** No new architectural patterns, no new auth schemes, no extra packages — unless explicitly asked.
- **Verify.** Run `dotnet build` and `dotnet test` before handing back. For behavior-visible changes, run the app.
- **Be brief.** Short sentences. Cut the fluff.
