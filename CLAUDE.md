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

**OnlineMasaRezervasyonSistemi** — an internal ASP.NET Core MVC app for reserving office desks/tables. Turkish domain naming throughout: `Masa` (desk/table), `Ofis` (office), `Departman` (department), `Randevu`/`RandevuKayit` (reservation), `RandevuKatilimcisi` (reservation participant), `Kullanici` (user), `Durum` (status), `Yetki` (role/permission).

Stack: **.NET 6.0**, ASP.NET Core MVC (Razor views, no Web API/minimal API endpoints), **EF Core 6.0.7** with the SQL Server provider, **FluentValidation** 11.1.x for input validation. No frontend framework — `wwwroot` ships a static Bootstrap-style admin theme (Node/gulp-built assets, vendored, not part of the .NET build graph).

## 2) Philosophy

1. **Write simple, unabstracted code.** This codebase is a classic N-layer app, not Clean/Hexagonal Architecture — don't introduce ports/adapters, mediators, or CQRS unless explicitly asked.
2. **Explicit over implicit.** Match the existing style: controllers call managers directly, managers call DALs directly. Don't hide this behind new indirection layers.
3. **No premature optimization.** Build the simplest thing that works for this layer count and this traffic profile (internal tool).
4. **Small diffs.** Change only what needs to change. Don't switch an untouched controller from manual instantiation to DI as a drive-by "improvement."
5. **Readability is king.** A junior engineer should be able to trace a request from `WebUI/Controllers` → `Business/Concrete` → `DataAccess/Concrete/EntityFramework` linearly.
6. **Focus on the data.** Understand `Entity/Concrete` (EF-mapped domain classes) and `Entity/DTOs` (read-projection shapes) before touching logic.
7. **Light dependencies.** The project already has its four approved packages (§11). Don't add new NuGet packages for something 20 lines of code can do.

---

## 3) Non-Negotiables

If any item below is violated, the change is invalid.

1. No secrets in code, tests, logs, or docs.
2. No unvalidated external input reaches `Business/Concrete` managers.
3. No breaking changes to `Entity/Concrete` classes that map to existing SQL Server tables without a plan for the schema change.
4. No layer-boundary violations (see §7).
5. No TODO placeholders in shipped code.
6. No silent test skips (if/when tests exist).
7. No untyped escape hatches (`dynamic`, `object`) without a justification comment.
8. No dependency additions without rationale.

---

## 4) Commands

This is a single Visual Studio solution (`OnlineMasaRezervasyon.sln`) with 5 projects, no separate build tool — use the `dotnet` CLI or Visual Studio.

```bash
# Restore + build the whole solution
dotnet build OnlineMasaRezervasyon.sln

# Run the web app (defaults from WebUI/Properties/launchSettings.json)
dotnet run --project WebUI

# Watch mode (auto-rebuild on file change)
dotnet watch run --project WebUI

# Run tests — NOTE: no test project exists yet in the .sln.
# If asked to add tests, create WebUI.Tests/Business.Tests/etc. as a new
# .csproj (xUnit + Moq are the .NET-idiomatic default) and add it to the .sln
# with `dotnet sln add`.

# EF Core migrations — NOTE: this project currently has NO Migrations folder.
# The DbContext (DataAccess/Concrete/EntityFramework/OnlineMasaRezervasyonContext.cs)
# is used against an existing SQL Server schema. Don't run
# `dotnet ef migrations add` / `dotnet ef database update` unless the user
# explicitly asks to introduce EF migrations — confirm first, since it changes
# how schema changes are made going forward.

# Publish a production build
dotnet publish WebUI -c Release -o ./publish
```

---

## 5) Working Agreement

### Before changing code

- Read the existing Abstract/Concrete pair for the feature (e.g. `IMasaService`/`MasaManager`, `IMasaDal`/`EfMasaDal`) before adding a new one.
- Identify constraints from `Entity/Concrete` classes and the `OnModelCreating` overrides in `OnlineMasaRezervasyonContext.cs` — some properties are intentionally remapped to different column names (e.g. `Durum.Durumm` → column `Durum`).
- Prefer editing existing layers over creating new ones.
- If multiple plausible implementations exist, match the pattern already used by sibling managers/DALs.

### While changing code

- Keep edits minimal and localized.
- Keep `Abstract` interfaces (`Business/Abstract`, `DataAccess/Abstract`) stable unless the change explicitly requires a new interface member.
- Add short intent comments only where logic is genuinely non-obvious (e.g. custom EF mapping quirks).

### After changing code

- Run `dotnet build` and fix all warnings/errors introduced by the change.
- If FluentValidation rules changed, verify the corresponding controller action still surfaces errors via `ModelState`.
- Ensure commit-ready state: no debug leftovers (`Console.WriteLine`, commented-out code), no dead code.

---

## 6) Code Style

### Formatting

- Standard C# conventions (4-space indentation, braces on their own line — this is the existing style in the repo, don't switch to K&R/same-line braces).
- Organize `using` directives: BCL (`System.*`) → third-party (`Microsoft.*`, `FluentValidation`) → project namespaces (`Core.*`, `Entity.*`, `DataAccess.*`, `Business.*`) — matches current files.
- Match the surrounding file. Don't fight existing style.

### Naming

- **Files/Classes**: PascalCase (`MasaManager.cs`, `EfMasaDal.cs`).
- **Interfaces**: `I` prefix (`IMasaService`, `IMasaDal`, `IEntity`, `IDto`).
- **Business layer**: interface in `Business/Abstract` suffixed `Service` (`IMasaService`); implementation in `Business/Concrete` suffixed `Manager` (`MasaManager`).
- **Data access layer**: interface in `DataAccess/Abstract` suffixed `Dal` (`IMasaDal`); EF implementation in `DataAccess/Concrete/EntityFramework` prefixed `Ef` and suffixed `Dal` (`EfMasaDal`).
- **Validators** (`Business/ValidationRules`): suffix `Validator`, extend `FluentValidation.AbstractValidator<T>` (`MasaValidator : AbstractValidator<Masa>`).
- **DTOs** (`Entity/DTOs`): suffix `DTO`, implement `Core.Entities.IDto` — used for read-only projections/joins (e.g. `MasaDTO` includes fields not on the `Masa` entity itself). Entities themselves (`Entity/Concrete`) implement `Core.Entities.IEntity` and are used directly as controller action parameters and view models — there is no separate web-layer `Request`/`Response` DTO convention in this codebase.
- **Methods/properties/variables**: PascalCase for public members and properties (C# convention), camelCase for locals and parameters.
- **Private fields**: existing code is inconsistent — `Business/Concrete` managers use `_camelCase` (`_masaDal`), while `WebUI/Controllers` fields have no underscore and no explicit access modifier (`MasaManager masaManager = new MasaManager(...)`). Match whichever file you're editing; don't normalize both styles in the same change.
- **Database**: Turkish table/column names, plural table names (`Masalar`, `Ofisler`, `Departmanlar`), configured either by convention (DbSet name) or explicit `ToTable`/`HasColumnName` in `OnModelCreating`.

---

## 7) Layering (N-Layer, one-way dependency)

Five projects, dependency direction is strictly one-way:

```
Core  ←  Entity  ←  DataAccess  ←  Business  ←  WebUI
```

- **`Core`** — framework-agnostic contracts only: `Entities/IEntity.cs`, `Entities/IDto.cs`, `DataAccess/IEntityRepository.cs` (generic CRUD contract), `DataAccess/EntityFramework/EfEntityRepositoryBase.cs` (generic EF base class other DALs inherit from). No business logic.
- **`Entity`** — plain classes only. `Concrete/` holds EF-mapped domain entities (`Masa`, `Ofis`, `Kullanici`, ...), `DTOs/` holds read-projection classes (`MasaDTO`, `KullaniciDTO`, `RandevuDTO`). No behavior, no EF attributes beyond what `OnModelCreating` needs.
- **`DataAccess`** — `Abstract/` interfaces (`IMasaDal`, one per entity) + `Concrete/EntityFramework/` implementations (`EfMasaDal : EfEntityRepositoryBase<Masa, OnlineMasaRezervasyonContext>, IMasaDal`) + the single `OnlineMasaRezervasyonContext : DbContext`. Custom queries/DTO projections live here (e.g. `EfMasaDal.GetMasaDto()`), not in `Business`.
- **`Business`** — `Abstract/` interfaces (`IMasaService`) + `Concrete/` managers (`MasaManager : IMasaService`, constructor-injected with the corresponding `*Dal` interface) + `ValidationRules/` FluentValidation validators. No EF/SQL Server–specific code here — managers only call `DataAccess.Abstract` interfaces.
- **`WebUI`** — the only ASP.NET Core project. `Controllers/` (MVC controllers), `Views/` (Razor `.cshtml`, one folder per controller matching action names), `ViewComponents/` (paired with `Views/Shared/Components/<Name>/Default.cshtml`), `Program.cs` (minimal hosting — `AddControllersWithViews()` only, no DI registrations for `Business`/`DataAccess` types today).

### Current wiring pattern — know this before "fixing" it

**Controllers instantiate managers and DALs directly with `new`** (e.g. `MasaManager masaManager = new MasaManager(new EfMasaDal());` in `WebUI/Controllers/MasaController.cs`). `Program.cs` does **not** register `IMasaService`/`IMasaDal` etc. in the ASP.NET Core DI container. This is the existing, consistent pattern across every controller — it is not a bug to silently fix. If asked to add a new controller/feature, follow the same manual-instantiation pattern for consistency. Only migrate to constructor injection + `builder.Services.AddScoped<...>()` if the user explicitly asks for that refactor (it would need to touch every existing controller to stay consistent, so treat it as its own scoped task, not a side effect of an unrelated change).

### Boundary Rules

- `Business/Concrete` managers depend only on `DataAccess/Abstract` interfaces — never instantiate `DataAccess/Concrete/EntityFramework` classes directly inside a manager (that wiring happens at the call site, currently in `WebUI/Controllers`).
- `Core` and `Entity` must stay free of EF Core–specific attributes/behavior beyond what `IEntity`/`IDto` require.
- Custom EF query logic (DTO projections, joins) belongs in `DataAccess/Concrete/EntityFramework/Ef*Dal.cs`, not in `Business` or `WebUI`.
- FluentValidation validators live in `Business/ValidationRules` and are invoked manually in controller actions (`validator.Validate(model)` → loop `results.Errors` → `ModelState.AddModelError`). There is no automatic validation pipeline (no `AddFluentValidationAutoValidation()`) — don't assume validation runs unless a controller calls it explicitly.

---

## 8) Error Handling

- No custom exception types exist in this codebase today. If domain-specific errors are needed, add them under a new `Business/Exceptions` (or similar) folder — don't assume one exists.
- `Program.cs` only wires the default `app.UseExceptionHandler("/Home/Error")` for non-development environments. There is no `try/catch` at the controller or manager layer currently — unhandled exceptions surface as the default MVC error page.
- Validation errors are the one handled error path: FluentValidation → `ModelState.AddModelError` → the view re-renders with `asp-validation-for` tag helpers (see `Views/Shared/_ValidationScriptsPartial.cshtml`).
- If asked to add structured error handling, use ASP.NET Core middleware (a custom exception-handling middleware or `ExceptionFilterAttribute` — .NET 6 predates `IExceptionHandler`) — confirm the approach with the user first since none exists today.

---

## 9) Testing

**No test project exists in the solution.** There is no `*.Tests.csproj`, no xUnit/NUnit/MSTest reference anywhere in the repo.

If asked to add tests:
- Create a new class library project (`dotnet new xunit -n Business.Tests`), add it to `OnlineMasaRezervasyon.sln` (`dotnet sln add Business.Tests/Business.Tests.csproj`), reference the project under test.
- **Business managers** (`Business/Concrete`): mock the `DataAccess/Abstract` interface (`IMasaDal`) with Moq, test manager logic (filtering, e.g. `MasaManager.GetAll()` only returning `Aktif == true` rows) in isolation.
- **Validators** (`Business/ValidationRules`): instantiate directly, assert `Validate(model).IsValid` and specific `Errors` for invalid inputs — no mocking needed, pure FluentValidation.
- **Controllers**: `Microsoft.AspNetCore.Mvc.Testing`/`WebApplicationFactory` for integration-style tests, or unit-test the action methods directly — but since controllers `new` up their own managers today, unit-testing a controller in isolation isn't possible without first extracting an interface or seam. Flag this to the user rather than silently refactoring the controller to enable testing.
- **DataAccess** (`Ef*Dal`): use EF Core's InMemory provider or SQLite in-memory for query-shape tests; don't hit the real SQL Server connection in tests.

---

## 10) Security

- **`DataAccess/Concrete/EntityFramework/OnlineMasaRezervasyonContext.cs` currently hardcodes a literal placeholder string `"connection string"` in `UseSqlServer(...)`.** This is not a real secret leak (it's an unfilled placeholder), but it also means the app cannot connect to a database as committed. Don't "fix" this by hardcoding a real connection string in source — if asked to wire up a real DB connection, read it from `appsettings.json`/environment variables (`builder.Configuration.GetConnectionString(...)`) and confirm with the user before changing `Program.cs`/`appsettings.json`.
- No authentication or authorization is implemented anywhere in this codebase — `Program.cs` calls `UseAuthorization()` but nothing populates `HttpContext.User`, there's no login/session/cookie/JWT middleware, and `Kullanici` (User) has no password field. Treat any "user identity" in controllers (e.g. `Profile/Index(Kullanici kullanici)`) as unauthenticated input from the request, not a trusted session — don't assume access control exists.
- EF Core parameterizes all LINQ-based queries automatically — never build SQL Server queries via raw string concatenation.
- FluentValidation is the input-validation layer on `Entity/Concrete` models before they reach `Business/Concrete` managers — extend the relevant `*Validator` when adding fields, don't validate ad hoc in the controller.
- Never log credentials or PII (note: `Kullanici.Eposta`/`Gsm` are PII — avoid logging full entity objects).

---

## 11) Dependencies

Approved packages (all in `WebUI.csproj`/`Business.csproj`/`Core.csproj`/`DataAccess.csproj`/`Entity.csproj`):

- ORM: `Microsoft.EntityFrameworkCore` + `Microsoft.EntityFrameworkCore.SqlServer`, pinned to `6.0.7` across `Core`, `DataAccess`, `Business`, `Entity`.
- Validation: `FluentValidation` `11.1.0` + `FluentValidation.AspNetCore` `11.1.2`.
- Scaffolding tool (dev-time only, not a runtime dependency): `Microsoft.VisualStudio.Web.CodeGeneration.Design` `6.0.8` in `WebUI.csproj`.

Before adding a new package:
1. Confirm no BCL/existing-package solution exists.
2. Keep the version pinned exactly (no floating ranges) — matches how every existing reference is pinned.
3. Add it to the correct project only — respect the layering in §7 (e.g. don't add an EF Core package to `Core`, don't add an ASP.NET Core package to `Business`/`DataAccess`).
4. Record a one-line rationale in the PR/commit description.

---

## 12) AI Interaction Rules

- **Stop and think.** Before making changes, trace the request through the actual layer chain (`WebUI` → `Business` → `DataAccess` → `Entity`) rather than assuming a different architecture.
- **Do not invent features.** No DI container migration, no auth system, no test framework choice — unless explicitly asked.
- **Verify.** Run `dotnet build` (and `dotnet run --project WebUI` if the change is behavior-visible) before handing the task back.
- **Be brief.** Use short sentences. Cut the fluff.
