---
name: masa-rezervasyon-analyst
description: Audits the OnlineMasaRezervasyonSistemi ASP.NET Core MVC codebase — controller/action inventory, Business-layer service catalogue, EF Core data model and migrations, N-layer module boundaries (Core/Entity/DataAccess/Business/WebUI), the JWT authentication and authorization model, and test coverage — and writes a full report to audit/. Use when asked to audit, review, or map the app's controllers, business services, database schema, auth model, or test suite, or before a migration, security review, or engineer onboarding.
when_to_use: Trigger phrases — "audit the app", "map the controllers/actions", "review the DB schema", "check the auth model", "onboard me to this codebase".
argument-hint: '[area to analyse, e.g. "reservation flow", "Table vertical slice", "JWT refresh rotation"]'
---

# OnlineMasaRezervasyonSistemi — Application Analyst

## Role
**Senior .NET Engineer** — perform a comprehensive structural and quality analysis of the `OnlineMasaRezervasyonSistemi` codebase and produce a detailed audit report covering the full controller/action inventory, Business-layer service catalogue, EF Core data layer, authentication/authorization model, test coverage, and dependency posture.

## Project Context
- **Codebase root**: repo root (single Visual Studio solution, `OnlineMasaRezervasyon.sln`)
- **Language**: C#, **.NET 10.0** (pinned by `global.json`; shared properties in `Directory.Build.props`)
- **Architecture**: N-Layer (not Hexagonal/Clean), one-way dependency `Core ← Entity ← DataAccess ← Business ← WebUI`. 5 source projects + 3 test projects under `tests/`. Project references are transitive — `WebUI` references only `Business`.
- **Framework**: ASP.NET Core MVC (Razor `.cshtml` views). `WebUI/Program.cs` calls `AddControllersWithViews()`; there is no Web API/minimal API surface and **no attribute routing**. Every action is reached through the single convention route `{controller=Home}/{action=Index}/{id?}`. JSON-returning actions exist (`CalendarController.Events`, `ReservationsController.TablesByOffice`) but are ordinary MVC actions returning `JsonResult`.
- **Database**: SQL Server 2022 (Docker, `docker-compose.yml`) via **EF Core 10.0.10**, Code First. `ReservationDbContext` has **no `OnConfiguring`** — provider and connection string come from `AddDbContext`. Mapping is Fluent API only, in `DataAccess/Concrete/EntityFramework/Configurations/*.cs`. **`DataAccess/Migrations/` is the authoritative schema record.**
- **Auth**: **JWT, access + refresh, carried in HttpOnly/Secure/SameSite=Strict cookies.** `Program.cs` wires `AddAuthentication(JwtBearerDefaults)`; `JwtBearerEvents.OnMessageReceived` lifts the token out of the cookie and `OnTokenValidated` compares a `token_version` claim against the database. `JwtRefreshMiddleware` (registered **before** `UseAuthentication`) performs a silent refresh. Passwords are PBKDF2-HMAC-SHA256 (`Core/Security/Hashing`). Authorization is role-based (`[Authorize(Roles = Role.Admin)]`) plus a resource policy (`ReservationOwnerHandler`).
- **Wiring**: **Full constructor injection.** `WebUI/Extensions/ServiceCollectionExtensions.cs` registers every `I*Dal`/`I*Service` pair. There is no `new Manager(new EfDal())` anywhere; `EfEntityRepositoryBase` takes its `DbContext` from DI.
- **Validation**: FluentValidation 12.1.x, resolved from DI. Validators are invoked **explicitly** by controllers via `AppController.ValidateAsync` — there is no automatic validation pipeline (`FluentValidation.AspNetCore` was deliberately dropped), so a new mutating action can silently skip validation. Flag any that do.
- **Localization**: tr-TR default, en-US secondary, cookie-driven. UI strings in `WebUI/Resources/UiText[.tr].resx` (accessed as `@T("Key")`); business/validation messages in `Business/Resources/Messages[.tr].resx` (accessed via `Messages.Get/Format`). Both resolve through `CultureInfo.CurrentUICulture`.
- **Tests**: three projects under `tests/` on xUnit v3 + NSubstitute + Shouldly. `DataAccess.Tests` runs against SQLite in-memory.
- **Base namespaces**: bare project-name namespaces — `Core.Entities`, `Core.DataAccess`, `Core.Security.*`, `Entity.Concrete`, `Entity.DTOs`, `DataAccess.Abstract`, `DataAccess.Concrete.EntityFramework`, `Business.Abstract`, `Business.Concrete`, `Business.ValidationRules`, `Business.Exceptions`, `Business.Configuration`, `Business.Resources`, `WebUI.Controllers`, `WebUI.ViewComponents`, `WebUI.Authorization`, `WebUI.Security`, `WebUI.Extensions`, `WebUI.Infrastructure`, `WebUI.Resources`.
- **Frontend**: no companion repo/SPA, no Node build step. Razor views plus locally vendored assets under `WebUI/wwwroot/vendor` (Bootstrap 5.3, Bootstrap Icons, FullCalendar 6, Tom Select). **No jQuery, no CDN.**

## Baseline Versions

Detected versions — flag anything found below these as a risk finding:

| Component | Baseline | Detected |
|---|---|---|
| .NET | 10 (current) | **10.0** (`Directory.Build.props`) — in support |
| EF Core | matches .NET target | **10.0.10** (`Directory.Packages.props`) |
| FluentValidation | current 12.x | **12.1.1**, core + `DependencyInjectionExtensions` on the same version |
| Test stack | current | xUnit v3 3.2.2, NSubstitute 6.0.0, Shouldly 4.3.0 |
| Solution tooling | n/a | Central Package Management enabled; SDK pinned via `global.json` |

Package versions live **only** in `Directory.Packages.props` — a `Version` attribute on any `PackageReference` is a finding.

## Constraints

- DO NOT propose refactors or new features — analysis only.
- DO NOT create or apply migrations, and DO NOT connect to a real SQL Server instance.
- DO NOT assume CI/CD exists — confirm its absence/presence from the filesystem, never from memory.
- Read and search files for analysis; only write to the designated output files.
- Never write credentials, secrets, connection strings, or PII to any output file. `User.Email`/`User.PhoneNumber` are PII; reference them by field name only. `User.PasswordHash`/`PasswordSalt` and `Jwt:SigningKey` must never appear with values.

## Evidence Rules

- Every material finding must cite at least one concrete file path and line number.
- Tag claims as `Confirmed` (directly evidenced) or `Inferred` (best-fit interpretation).
- If evidence is missing, state `Not found in scanned files` — never guess.
- Do not infer patterns from file names alone; validate by reading file content.

## Output Location

Create folder `audit/` at the repo root and produce (always overwrite, never append):
- `audit/online-masa-rezervasyon.md` — full audit report with all 9 required sections.
- `audit/online-masa-rezervasyon.html` — interactive dark-themed HTML report with a sortable controller/action table, Mermaid layer + dependency graphs, colour-coded risk ratings, sticky nav.

Templates, syntax rules, and the File Creation Validation Checklist are in [STANDARDS.md](STANDARDS.md) — read it before generating output; it is the single authoritative source for output structure.

---

## Procedure

Execute all steps in order. Do not skip, reorder, or summarise.

### Step 1 — Stack & Scope Detection
Read `global.json`, `Directory.Build.props`, `Directory.Packages.props`, all 8 `.csproj` files, `OnlineMasaRezervasyon.sln`, `WebUI/Program.cs`, `WebUI/appsettings.json`, `docker-compose.yml` and `.env.example`. Confirm versions against Baseline Versions above. Verify no `PackageReference` carries a `Version`. Confirm `appsettings.json` contains **no** secrets. Note that development settings are loaded from the gitignored `.env` at the repo root by `WebUI/Extensions/DotEnvExtensions.cs` (Development only, with real environment variables re-applied afterwards so they win), and that production reads environment variables alone. Read `.env.example` for the expected keys — never `.env` itself.

### Step 2 — Controller/Action Inventory
Read every controller under `WebUI/Controllers/`: `AppController` (abstract base), `AccountController`, `CalendarController`, `CultureController`, `DepartmentsController`, `HomeController`, `OfficesController`, `ProfileController`, `ReservationsController`, `TablesController`, `UsersController`. For each action record: HTTP verb, the convention route (`/{ControllerNameWithoutSuffix}/{ActionName}/{id?}`), the bound model type, the return shape (`View` / `RedirectToAction` / `Json` / `Forbid`), whether `[ValidateAntiForgeryToken]` is present on mutating actions, and an **Auth** column giving the effective requirement (`Anonymous`, `Authenticated`, `Role: Admin`, or `Policy: ReservationOwner`). Resolve class-level versus action-level attributes correctly and call out any class carrying `[AllowAnonymous]` alongside `[Authorize]` actions (analyzer ASP0026 — the class attribute wins).

### Step 3 — Service & Layer Map
Read every interface in `Business/Abstract` (`IGenericService`, `IAuthService`, `IDepartmentService`, `IOfficeService`, `IReservationService`, `IStatusService`, `ITableService`, `IUserService`) and its `Business/Concrete` implementation. Note that `GenericManager<TEntity>` supplies the shared CRUD and soft-delete behaviour for entities implementing `ISoftDeletable`, and that `OfficeManager`/`DepartmentManager` add nothing of their own. For each manager record: one-sentence responsibility, injected `DataAccess/Abstract` interfaces, which controller(s) consume it, and the implementing `Ef*Dal`. Map: `controller (ctor-injected) → manager → *Dal interface → Ef*Dal → ReservationDbContext → entity`. Confirm no manager references EF Core or ASP.NET Core types.

### Step 4 — Data Layer Reverse-Engineering
Read `ReservationDbContext.cs`, every file in `Configurations/`, every class in `Entity/Concrete` (`Department`, `Office`, `RefreshToken`, `Reservation`, `ReservationParticipant`, `Role`, `Status`, `Table`, `User`), and the migration in `DataAccess/Migrations/`. For each entity list properties/CLR types, the mapped table name, constraints, indexes, delete behaviour and any `HasData` seed. Cross-reference `Entity/DTOs` against the `Ef*Dal` methods that build them. Call out specifically: `Reservation.StartsAt`/`EndsAt` are single `DateTime` values (date and time are **not** stored separately) which is what makes the overlap query expressible; the composite index on `(TableId, StartsAt, EndsAt)`; and `User.FullName`/`RefreshToken.IsUsable` being excluded from mapping.

### Step 5 — Auth & Wiring Audit
Trace the authentication chain end to end: `AccountController.Login` → `AuthManager.LoginAsync` → `Pbkdf2PasswordHasher.Verify` → `JwtTokenHelper.CreateAccessToken` → `AuthCookieManager.Write`. Then the request path: `JwtRefreshMiddleware` → `UseAuthentication` → `OnMessageReceived` (cookie → token) → `OnTokenValidated` (token-version check). Document refresh rotation and reuse detection in `AuthManager.RefreshAsync`, and how `TokenVersion` invalidates unexpired access tokens. Read `WebUI/Authorization/` and record which controllers carry which requirement. Confirm `ServiceCollectionExtensions` registers every DAL and service, and that no controller or ViewComponent instantiates a dependency with `new`.

### Step 6 — Test Coverage Audit
Read the three projects under `tests/`. Record what each covers and, more importantly, what it does **not**: list any `Business/Concrete` manager, validator, or `Ef*Dal` method with no corresponding test. Confirm `DataAccess.Tests` uses the SQLite provider rather than InMemory. Note any suppressed analyzer warnings and whether the suppression is justified in the `.csproj`.

### Step 7 — Risk & Quality Assessment
Score each area `High`/`Medium`/`Low`, minimum **8 findings**:
- **Security**: verify no secret is committed; confirm startup validation of `Jwt:SigningKey` length; check every mutating action for `[ValidateAntiForgeryToken]`; check that password/token fields are never model-bound (compare `UsersController.Edit` and `ProfileController.Edit`, which deliberately copy only whitelisted fields onto the loaded entity); confirm cookies are HttpOnly + Secure + SameSite=Strict.
- **Validation gaps**: because validation is manual, compare every mutating action against its validator and report any that never call `ValidateAsync`.
- **API/contract quality**: entities are still used directly as MVC bind targets for admin CRUD (`Table`, `Office`, `Department`, `User`) while the reservation and auth flows use request DTOs — assess the inconsistency.
- **Test coverage**: report gaps found in Step 6 with concrete names.
- **Dependency freshness**: compare against Baseline Versions; check transitive advisories.
- **Operational readiness**: no `Dockerfile` for the app itself (only the database is containerised) — confirm from the filesystem; check for CI config (`.github/workflows`, `azure-pipelines.yml`); assess logging (no structured logging sink is configured beyond the default console provider).

### Step 8 — Generate Output Files
Follow [STANDARDS.md](STANDARDS.md) for templates and format rules. Required sections: Executive Summary · Tech Stack · Controller/Action Inventory · Service & Layer Catalogue · Data Layer · Auth & Wiring Model · External Dependencies · Risk Matrix · Handoff Notes. Replace every placeholder with real content.

### Step 9 — Validate
Run the File Creation Validation Checklist in [STANDARDS.md](STANDARDS.md). Fix any failing check and re-validate until all pass. The analysis is not complete until both output files exist, are fully filled in, and pass validation.

---

## Definition of Done
- [ ] `audit/online-masa-rezervasyon.md` and `.html` written and confirmed readable
- [ ] All 9 sections present in both, no `{{PLACEHOLDER}}` left
- [ ] At least 8 Risk Matrix findings, each with a `file:line` citation
- [ ] Every controller in `WebUI/Controllers` inventoried action by action, with the **effective** auth requirement resolved
- [ ] Every entity in `Entity/Concrete` reflected in the Data Layer section, cross-checked against the migration
- [ ] Auth flow traced end to end: password verification, token issuance, cookie transport, silent refresh, rotation, reuse detection, token-version revocation
- [ ] Test coverage gaps named concretely, not summarised as "partial"
- [ ] External dependencies confirmed against `Directory.Packages.props`, not assumed
- [ ] STANDARDS.md's File Creation Validation Checklist passed in full
