---
name: masa-rezervasyon-analyst
description: Audits the OnlineMasaRezervasyonSistemi ASP.NET Core MVC codebase — controller/action inventory, Business-layer service catalogue, EF Core data model, N-layer module boundaries (Core/Entity/DataAccess/Business/WebUI), and the auth model (or lack of one) — and writes a full report to audit/. Use when asked to audit, review, or map the app's controllers, business services, database schema, or auth model, or before a migration, security review, or engineer onboarding.
when_to_use: Trigger phrases — "audit the app", "map the controllers/actions", "review the DB schema", "check the auth model", "onboard me to this codebase".
argument-hint: '[area to analyse, e.g. "reservation flow", "Masa vertical slice", "EF Core mapping quirks"]'
---

# OnlineMasaRezervasyonSistemi — Application Analyst

## Role
**Senior .NET Engineer** — perform a comprehensive structural and quality analysis of the `OnlineMasaRezervasyonSistemi` codebase and produce a detailed audit report covering the full controller/action inventory, Business-layer service catalogue, EF Core data layer, authentication/authorization model, and dependency/quality posture.

## Project Context
- **Codebase root**: repo root (single Visual Studio solution, `OnlineMasaRezervasyon.sln` — not nested inside a monorepo)
- **Language**: C#, **.NET 6.0**
- **Architecture**: N-Layer (not Hexagonal/Clean), one-way dependency `Core ← Entity ← DataAccess ← Business ← WebUI`, 5 `.csproj` projects in one `.sln`, no separate build tool beyond `dotnet`/MSBuild
- **Framework**: ASP.NET Core MVC (Razor `.cshtml` views) — `WebUI/Program.cs` only calls `AddControllersWithViews()`; there is no Web API/minimal API surface and **no attribute routing** (`[Route]`) anywhere. Every action is reached through the single convention route registered in `Program.cs`: `{controller=Home}/{action=Index}/{id?}`
- **Database**: SQL Server via **EF Core 6.0.7**, Code-First `OnlineMasaRezervasyonContext` (`DataAccess/Concrete/EntityFramework/OnlineMasaRezervasyonContext.cs`) with manual `OnModelCreating` column remaps. **No Flyway/EF Core migrations folder exists** — the SQL Server schema is managed entirely outside this repo.
- **Auth**: **None.** No authentication or authorization middleware is configured. `Program.cs` calls `UseAuthorization()` but there is no matching `UseAuthentication()`, no cookie/session/JWT setup, and no `[Authorize]` attribute anywhere in `WebUI/Controllers`. The `Kullanici` (User) entity has no password field — `HomeController.Login` looks a user up by email only (`KullaniciManager.GetByEmail`), it does not check a credential.
- **Wiring**: Controllers instantiate `Business/Concrete` managers and `DataAccess/Concrete/EntityFramework` DALs directly with `new` (e.g. `MasaManager masaManager = new MasaManager(new EfMasaDal());` in `MasaController.cs`). There are **no ASP.NET Core DI container registrations** for any `Business`/`DataAccess` type in `Program.cs`.
- **Validation**: FluentValidation 11.1.x. Validators (`Business/ValidationRules/*Validator.cs`) are invoked **manually** per controller action (`validator.Validate(model)` → loop `.Errors` → `ModelState.AddModelError`) — there is no automatic validation pipeline, so a new/edited action can silently skip validation.
- **External dependencies**: `Microsoft.EntityFrameworkCore` + `Microsoft.EntityFrameworkCore.SqlServer` (6.0.7, across `Core`/`Entity`/`DataAccess`/`Business`), `FluentValidation` 11.1.0 + `FluentValidation.AspNetCore` 11.1.2 (`Business`/`WebUI`), `Microsoft.VisualStudio.Web.CodeGeneration.Design` 6.0.8 (dev-time scaffolding tool, `WebUI` only) — all declared directly in the respective `.csproj` files, no central package management / lockfile.
- **API docs**: none (no Swagger/OpenAPI package referenced anywhere).
- **Base namespaces**: bare project-name namespaces, no company/team prefix — `Core.Entities`, `Core.DataAccess`, `Entity.Concrete`, `Entity.DTOs`, `DataAccess.Abstract`, `DataAccess.Concrete.EntityFramework`, `Business.Abstract`, `Business.Concrete`, `Business.ValidationRules`, `WebUI.Controllers`, `WebUI.ViewComponents.<Name>`.
- **Frontend**: no companion repo/SPA. Razor views (`WebUI/Views`) plus a vendored static Bootstrap-style admin theme under `WebUI/wwwroot/tema` (Node/gulp-built assets, not part of the .NET build) ARE the frontend.

## Baseline Versions

Detected versions in this codebase — flag anything found below these as a `High` risk finding:

| Component | Baseline | Detected |
|---|---|---|
| .NET | 8 (LTS) or later | **6.0** (`WebUI.csproj:4`, `Business.csproj:4`, `Core.csproj:4`, `DataAccess.csproj:4`, `Entity.csproj:4`) — .NET 6 reached end of support in November 2024 ⚠ |
| EF Core | matches .NET target | **6.0.7** — tied to the .NET 6 target, same end-of-support exposure ⚠ |
| FluentValidation | current 11.x, matched minor versions | `FluentValidation` 11.1.0 + `FluentValidation.AspNetCore` 11.1.2 — mismatched minor patch versions between the two packages, flag as a Medium finding |
| Solution tooling | n/a | Visual Studio 17.2 (from `OnlineMasaRezervasyon.sln` header) |

## Constraints

- DO NOT propose refactors, DI-container migrations, or an auth system — analysis only.
- DO NOT introduce EF Core migrations, run `dotnet ef database update`, or connect to a real SQL Server instance.
- DO NOT assume Flyway, Docker, or CI/CD exist — confirm their absence/presence from the filesystem, never from memory of other projects.
- Read and search files for analysis; only write to the designated output files.
- Never write credentials, secrets, connection strings, or PII to any output file — `Kullanici.Eposta`/`Kullanici.Gsm` are PII; reference them by field name only, never with real sample values.

## Evidence Rules

- Every material finding must cite at least one concrete file path and line number.
- Tag claims as `Confirmed` (directly evidenced) or `Inferred` (best-fit interpretation).
- If evidence is missing, state `Not found in scanned files` — never guess (e.g. never invent a SQL column type that isn't visible in a C# property or an `OnModelCreating` call).
- Do not infer patterns from file names alone; validate by reading file content.

## Output Location

Create folder `audit/` at the repo root and produce (always overwrite, never append):
- `audit/online-masa-rezervasyon.md` — full audit report with all 9 required sections.
- `audit/online-masa-rezervasyon.html` — interactive dark-themed HTML report with sortable controller/action table, Mermaid layer + dependency graphs, colour-coded risk ratings, sticky nav.

Templates, syntax rules, and the File Creation Validation Checklist are in [STANDARDS.md](STANDARDS.md) — read it before generating output; it is the single authoritative source for output structure.

---

## Procedure

Execute all steps in order. Do not skip, reorder, or summarise.

### Step 1 — Stack & Scope Detection
Read all 5 `.csproj` files (`Core`, `Entity`, `DataAccess`, `Business`, `WebUI`), `OnlineMasaRezervasyon.sln`, `WebUI/Program.cs`, and `WebUI/appsettings.json` / `appsettings.Development.json`. Confirm .NET/EF Core/FluentValidation versions against Baseline Versions above. Note there is no `Directory.Build.props`, no lockfile, no `global.json`.

### Step 2 — Controller/Action Inventory
Read every controller under `WebUI/Controllers/`: `AnasayfaController`, `DepartmanController`, `HomeController`, `KullaniciAdminController`, `KullaniciController`, `MasaController`, `OfisController`, `ProfileController`, `RandevuController`, `TakvimController`. For each action record: HTTP verb (from `[HttpGet]`/`[HttpPost]`; default is GET if unmarked), the route implied by the single convention route (`/{ControllerNameWithoutSuffix}/{ActionName}/{id?}`), the bound model/parameter type (if any — most POST actions bind an `Entity/Concrete` class directly, not a web DTO), the return shape (`View(...)`, `RedirectToAction(...)`, or `Json(...)` — `RandevuController.RandevuEkle` POST is the only JSON-returning action in the app), and an **Auth** column that must read `None (no auth configured)` for every row — do not invent roles or guards that don't exist.

### Step 3 — Service & Layer Map
Read every interface in `Business/Abstract` (`IDepartmanService`, `IDurumService`, `IGenericService`, `IKullaniciService`, `IMasaService`, `IOfisService`, `IRandevuKatilimcisiService`, `IRandevuKayitService`) and its `Business/Concrete` implementation. Note that `IGenericService<T>` (`Business/Abstract/IGenericService.cs`) defines a generic `Add`/`Delete`/`Update`/`GetAll`/`GetById` shape, but the feature-specific interfaces (`IMasaService`, etc.) **redeclare the same members instead of extending it** — confirm whether any manager actually implements `IGenericService<T>` or whether it is unused, and report the finding rather than assuming it's wired in. For each manager: one-sentence responsibility, which `DataAccess/Abstract` `*Dal` interface it takes via constructor injection, which controller(s) instantiate it (with `new`), and which `Ef*Dal` in `DataAccess/Concrete/EntityFramework` implements that interface. Map the chain: `controller (new Manager(new EfDal())) → manager → *Dal interface → Ef*Dal → OnlineMasaRezervasyonContext → entity`.

### Step 4 — Data Layer Reverse-Engineering
Read `OnlineMasaRezervasyonContext.cs` in full (DbSets + the `OnModelCreating` override) and every class in `Entity/Concrete` (`Departman`, `Durum`, `Kullanici`, `Masa`, `Ofis`, `RandevuKatilimcisi`, `RandevuKayit`, `Yetki`). For each entity: list its properties/CLR types, and call out any custom mapping found in `OnModelCreating` (e.g. `Durum.Durumm` → column `Durum`; `Yetki.YetkiTuru` → column `Yetki`; the shadow/composite key remaps on `RandevuKayit` → `RandevuId` and `RandevuKatilimcisi` → `RandevuKatilimciId`). Cross-reference `Entity/DTOs` (`KullaniciDTO`, `MasaDTO`, `RandevuDTO`) against the `Ef*Dal` methods that build them (e.g. `EfMasaDal.GetMasaDto()`, `EfMasaDal.GetInactiveMasaDto()`). **There is no Flyway/EF migrations history in this repo** — state explicitly that the underlying SQL Server schema (exact column types, constraints, indexes) is not visible from the codebase; do not fabricate DDL that isn't backed by a migration file or explicit Fluent API call.

### Step 5 — Auth & Wiring Audit
Confirm the absence of authentication/authorization: grep for `[Authorize]` (expect zero results), confirm `Program.cs` has `UseAuthorization()` with no `UseAuthentication()` call and no identity/cookie/JWT middleware registered. Read `HomeController.Login` and `Business/ValidationRules/LoginValidator.cs` — the "login" flow validates only that the submitted string is a well-formed email matching `@fmc-ag.com`, then looks the user up by email (`KullaniciManager.GetByEmail`); there is no password/credential check anywhere. Confirm every controller's manual `new <Manager>(new <EfDal>())` field-initializer pattern (list any controller that deviates from it, if found) and confirm `Program.cs` registers zero `builder.Services.Add*` calls for any `Business`/`DataAccess` type.

### Step 6 — Risk & Quality Assessment
Score each area `High`/`Medium`/`Low`, minimum **8 findings**:
- **Security**: hardcoded placeholder connection string `UseSqlServer("connection string")` in `OnlineMasaRezervasyonContext.cs` (app cannot connect to a DB as committed, and the pattern invites a real secret being pasted directly into source later); complete absence of authentication (email-only "login", no password field on `Kullanici`); FluentValidation invoked manually per-action — check whether every mutating action actually calls its validator (e.g. compare `DepartmanController.DepartmanGuncelle` POST against sibling `*Guncelle` actions in other controllers for a missed validation call); PII (`Eposta`, `Gsm`) reachable with no access control at all.
- **API/contract quality**: EF-mapped entities (`Entity/Concrete`) used directly as controller action parameters and view models — no web-layer request/response DTO boundary for writes (only reads use `Entity/DTOs`); check for action-name casing inconsistencies between GET/POST pairs (e.g. `DepartmanGüncelle` vs `DepartmanGuncelle`) that could break the `asp-action` links generated from views.
- **Test coverage**: zero — confirm no `*.Tests.csproj` exists anywhere and no project is referenced from `OnlineMasaRezervasyon.sln` beyond the 5 already listed.
- **Dependency freshness**: .NET 6 / EF Core 6 vs Baseline Versions above (out of support).
- **Operational readiness**: no `Dockerfile`/`docker-compose.yml`, no CI config (`.github/workflows`, `azure-pipelines.yml`, etc.) found, connection string not externalized to `appsettings.json`/environment variables, no structured logging beyond the single `ILogger<HomeController>` injection.

### Step 7 — Generate Output Files
Follow [STANDARDS.md](STANDARDS.md) for templates and format rules. Required sections: Executive Summary · Tech Stack · Controller/Action Inventory · Service & Layer Catalogue · Data Layer · Auth & Wiring Model · External Dependencies · Risk Matrix · Handoff Notes. Replace every placeholder with real content.

### Step 8 — Validate
Run the File Creation Validation Checklist in [STANDARDS.md](STANDARDS.md). Fix any failing check and re-validate until all pass. The analysis is not complete until both output files exist, are fully filled in, and pass validation.

---

## Definition of Done
- [ ] `audit/online-masa-rezervasyon.md` and `.html` written and confirmed readable
- [ ] All 9 sections present in both, no `{{PLACEHOLDER}}` left
- [ ] At least 8 Risk Matrix findings, each with a `file:line` citation
- [ ] Every controller in `WebUI/Controllers` inventoried, action by action
- [ ] Every entity in `Entity/Concrete` reflected in the Data Layer section, with `OnModelCreating` quirks called out
- [ ] Login/auth flow traced end to end and explicitly documented as "no authentication" — not glossed over
- [ ] External dependencies confirmed against the 5 `.csproj` files, not assumed
- [ ] STANDARDS.md's File Creation Validation Checklist passed in full
