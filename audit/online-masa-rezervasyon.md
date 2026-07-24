# OnlineMasaRezervasyonSistemi — Application Audit

**Generated:** 2026-07-23 &nbsp;·&nbsp; **Revised:** 2026-07-24 (findings 1–4 and 6 remediated — see §Remediation)

---

## 1. Executive Summary

`OnlineMasaRezervasyonSistemi` is an internal ASP.NET Core MVC desk-booking application on .NET 10, structured as a strict five-layer N-Layer solution (`Core ← Entity ← DataAccess ← Business ← WebUI`) with three test projects. The architecture is clean and consistently applied: every dependency is constructor-injected, the Business layer is provably free of EF Core and ASP.NET Core types, package versions are centralized, and the schema is Code First with a migration checked in. Authentication is a complete JWT implementation — access plus refresh tokens carried in HttpOnly/Secure/SameSite=Strict cookies, with refresh rotation, reuse detection and a `token_version` claim that revokes access tokens before they expire. Overall risk posture is **Low-to-Medium**; there are no committed secrets, no injection-prone SQL, and no missing anti-forgery protection.

Three findings were identified as priorities. **All three have since been fixed, tested and re-verified live** — details in the Remediation subsection under §8 and the ✅ rows in the Risk Matrix:

1. ✅ **Uncaught exceptions returned an empty HTTP 500 body.** Middleware ordering placed `UseExceptionHandler()` (parameterless, no re-execute path) outside `UseStatusCodePagesWithReExecute`, so a thrown exception unwound past the status-code middleware and nothing was written. **Fixed** by collapsing to a single `UseExceptionHandler("/Home/Error")` in every environment (`WebUI/Program.cs:30-44`) and mapping the status code in `GlobalExceptionHandler` (`GlobalExceptionHandler.cs:37-53`). Re-verified live: `GET /Offices/Edit/99999` now returns `404` with a 2,474-byte themed HTML body (previously `500`, zero bytes, no `Content-Type`).
2. ✅ **`ReservationsController.ChangeStatus` accepted an unvalidated `statusId`** (`ReservationsController.cs:80-96`). The value was written straight to the entity, so an arbitrary integer reached the foreign key. **Fixed** in `ReservationManager.ChangeStatusAsync` by rejecting any id outside the seeded status set with `NotFoundException` before any DAL call. Re-verified live: `statusId=999` → `404`, database status unchanged; `statusId=2` → `302`, status updated.
3. ✅ **Concrete test gaps** — `TableManager`, `UserManager`, `StatusManager` and three of four custom-query DALs were untested. **Fixed** by adding 43 tests (suite grew from 144 to **187, all passing**): manager tests for all three, DAL tests for `EfUserDal`/`EfTableDal`/`EfRefreshTokenDal`/`EfReservationParticipantDal`, `GlobalExceptionHandler` mapping tests, and the `ChangeStatus` validation cases above.

---

## 2. Tech Stack

| Component | Version | Notes |
|---|---|---|
| .NET | 10.0 | `Directory.Build.props:4`; SDK pinned to 10.0.301 with `allowPrerelease: false` in `global.json:3-5`. In support. |
| ASP.NET Core MVC | 10.0 | `WebUI/Program.cs:16` — `AddControllersWithViews()`. Razor views only; no Web API or minimal-API surface. |
| Entity Framework Core | 10.0.10 | `Directory.Packages.props:9`. Code First; migration present. |
| EF Core SQL Server provider | 10.0.10 | `Directory.Packages.props:10`. Referenced by `DataAccess` only (`DataAccess/DataAccess.csproj:5`). |
| EF Core Design (tooling) | 10.0.10 | `Directory.Packages.props:11`, `PrivateAssets=all` (`DataAccess/DataAccess.csproj:6-9`) — correctly excluded from the runtime graph. |
| FluentValidation | 12.1.1 | `Directory.Packages.props:15`. Core and `DependencyInjectionExtensions` (`:16`) are on the same version — no drift. |
| JwtBearer / IdentityModel | 10.0.10 / 8.21.0 | `Directory.Packages.props:21-22`. JwtBearer in `WebUI` only; IdentityModel in `Core`. |
| Test stack | xUnit v3 3.2.2 · NSubstitute 6.0.0 · Shouldly 4.3.0 | `Directory.Packages.props:28,30,31` |
| Database | SQL Server 2022 (Docker) | `docker-compose.yml:3`, port 1433 (`:10`), named volume `mssql-data` (`:11-12`), health check on `sqlcmd` (`:13-20`). |
| Front-end assets | Bootstrap 5.3 · Bootstrap Icons · FullCalendar 6 · Tom Select | Vendored under `WebUI/wwwroot/vendor`. No CDN, no jQuery, no Node build step. |

**Central Package Management** is enabled (`Directory.Packages.props:4`) with transitive pinning (`:5`). Verified: **no `PackageReference` in any of the eight `.csproj` files carries a `Version` attribute.** `SQLitePCLRaw.bundle_e_sqlite3` is pinned to 3.0.4 (`:35`) specifically to lift the transitive 2.1.11 that carries advisory GHSA-2m69-gcr7-jv3q — the rationale is recorded in a comment (`:33-34`).

**Solution contents** (`OnlineMasaRezervasyon.sln:6-22`): five source projects (`Entity`, `DataAccess`, `Business`, `Core`, `WebUI`) plus a `tests` solution folder containing `Business.Tests`, `DataAccess.Tests`, `WebUI.Tests`.

### Configuration and secrets

`WebUI/appsettings.json` contains **no secrets** — only logging levels, `AllowedHosts`, non-sensitive `Jwt` metadata (issuer, audience, lifetimes) and `Registration` policy. Confirmed by reading all 23 lines.

Development settings are loaded from the gitignored `.env` at the repository root by `WebUI/Extensions/DotEnvExtensions.cs`, wired in `WebUI/Program.cs:9-14` under an `IsDevelopment()` guard. The connection string is derived from `MSSQL_SA_PASSWORD` — the same variable `docker-compose.yml:7` consumes — so the database password exists in exactly one place. Real environment variables are re-applied after `.env` (`DotEnvExtensions.cs:65`) so they retain highest precedence. Production reads environment variables alone. Expected keys are documented in `.env.example:7,12-13,17,20-22`; `.env` itself was not read, per the audit constraints.

---

## 3. Controller/Action Inventory

Routing is convention-based from the single route in `WebUI/Program.cs:59-61` (`{controller=Home}/{action=Index}/{id?}`) — there is **no attribute routing anywhere**. The Auth column states the *effective* requirement after resolving class-level and action-level attributes together.

`AppController` (`WebUI/Controllers/AppController.cs`) is an abstract base with no actions; it supplies `ValidateAsync` (`:20-38`), `AddBusinessError` (`:41-44`) and `Notify` (`:47-51`).

| Verb | Route | Handler | Auth | Anti-forgery | Bound Model | Returns |
|---|---|---|---|---|---|---|
| GET | `/Account/Login` | `AccountController#Login` | Anonymous | n/a | `returnUrl` | View / RedirectToAction |
| POST | `/Account/Login` | `AccountController#Login` | Anonymous | yes | `LoginDto` | View / Redirect |
| GET | `/Account/Register` | `AccountController#Register` | Anonymous | n/a | — | View / RedirectToAction |
| POST | `/Account/Register` | `AccountController#Register` | Anonymous | yes | `RegisterDto` | View / RedirectToAction |
| POST | `/Account/Logout` | `AccountController#Logout` | Authenticated | yes | — | RedirectToAction |
| POST | `/Account/LogoutEverywhere` | `AccountController#LogoutEverywhere` | Authenticated | yes | — | RedirectToAction |
| GET | `/Account/AccessDenied` | `AccountController#AccessDenied` | Anonymous | n/a | — | View |
| GET | `/Calendar/Index` | `CalendarController#Index` | Authenticated | n/a | — | View |
| GET | `/Calendar/Events` | `CalendarController#Events` | Authenticated | n/a | `start`, `end`, `officeId`, `onlyMine` | Json |
| POST | `/Culture/Set` | `CultureController#Set` | Anonymous | yes | `culture`, `returnUrl` | Redirect / RedirectToAction |
| GET | `/Departments/Index` | `DepartmentsController#Index` | Role: Admin | n/a | — | View |
| GET | `/Departments/Inactive` | `DepartmentsController#Inactive` | Role: Admin | n/a | — | View |
| GET | `/Departments/Create` | `DepartmentsController#Create` | Role: Admin | n/a | — | View |
| POST | `/Departments/Create` | `DepartmentsController#Create` | Role: Admin | yes | `DepartmentRequestDto` | View / RedirectToAction |
| GET | `/Departments/Edit/{id}` | `DepartmentsController#Edit` | Role: Admin | n/a | `id` | View |
| POST | `/Departments/Edit` | `DepartmentsController#Edit` | Role: Admin | yes | `DepartmentRequestDto` | View / RedirectToAction |
| POST | `/Departments/Delete/{id}` | `DepartmentsController#Delete` | Role: Admin | yes | `id` | RedirectToAction |
| POST | `/Departments/Restore/{id}` | `DepartmentsController#Restore` | Role: Admin | yes | `id` | RedirectToAction |
| GET | `/Home/Index` | `HomeController#Index` | Authenticated | n/a | — | View |
| GET | `/Home/Error` | `HomeController#Error` | Anonymous | n/a | `statusCode` | View |
| GET | `/Offices/Index` | `OfficesController#Index` | Role: Admin | n/a | — | View |
| GET | `/Offices/Inactive` | `OfficesController#Inactive` | Role: Admin | n/a | — | View |
| GET | `/Offices/Create` | `OfficesController#Create` | Role: Admin | n/a | — | View |
| POST | `/Offices/Create` | `OfficesController#Create` | Role: Admin | yes | `OfficeRequestDto` | View / RedirectToAction |
| GET | `/Offices/Edit/{id}` | `OfficesController#Edit` | Role: Admin | n/a | `id` | View |
| POST | `/Offices/Edit` | `OfficesController#Edit` | Role: Admin | yes | `OfficeRequestDto` | View / RedirectToAction |
| POST | `/Offices/Delete/{id}` | `OfficesController#Delete` | Role: Admin | yes | `id` | RedirectToAction |
| POST | `/Offices/Restore/{id}` | `OfficesController#Restore` | Role: Admin | yes | `id` | RedirectToAction |
| GET | `/Profile/Index` | `ProfileController#Index` | Authenticated | n/a | — | View |
| GET | `/Profile/Edit` | `ProfileController#Edit` | Authenticated (self only) | n/a | — | View |
| POST | `/Profile/Edit` | `ProfileController#Edit` | Authenticated (self only) | yes | `ProfileEditRequestDto` | View / RedirectToAction |
| GET | `/Reservations/Index` | `ReservationsController#Index` | Authenticated | n/a | — | View |
| GET | `/Reservations/Create` | `ReservationsController#Create` | Authenticated | n/a | `startsAt`, `endsAt` | View |
| POST | `/Reservations/Create` | `ReservationsController#Create` | Authenticated | yes | `ReservationRequestDto` | View / RedirectToAction |
| POST | `/Reservations/ChangeStatus/{id}` | `ReservationsController#ChangeStatus` | Policy: ReservationOwner | yes | `id`, `statusId` | RedirectToAction / Forbid |
| POST | `/Reservations/Cancel/{id}` | `ReservationsController#Cancel` | Policy: ReservationOwner | yes | `id` | RedirectToAction / Forbid |
| GET | `/Reservations/TablesByOffice` | `ReservationsController#TablesByOffice` | Authenticated | n/a | `officeId` | Json |
| GET | `/Tables/Index` | `TablesController#Index` | Role: Admin | n/a | — | View |
| GET | `/Tables/Inactive` | `TablesController#Inactive` | Role: Admin | n/a | — | View |
| GET | `/Tables/Create` | `TablesController#Create` | Role: Admin | n/a | — | View |
| POST | `/Tables/Create` | `TablesController#Create` | Role: Admin | yes | `TableRequestDto` | View / RedirectToAction |
| GET | `/Tables/Edit/{id}` | `TablesController#Edit` | Role: Admin | n/a | `id` | View |
| POST | `/Tables/Edit` | `TablesController#Edit` | Role: Admin | yes | `TableRequestDto` | View / RedirectToAction |
| POST | `/Tables/Delete/{id}` | `TablesController#Delete` | Role: Admin | yes | `id` | RedirectToAction |
| POST | `/Tables/Restore/{id}` | `TablesController#Restore` | Role: Admin | yes | `id` | RedirectToAction |
| GET | `/Users/Index` | `UsersController#Index` | Role: Admin | n/a | — | View |
| GET | `/Users/Inactive` | `UsersController#Inactive` | Role: Admin | n/a | — | View |
| GET | `/Users/Edit/{id}` | `UsersController#Edit` | Role: Admin | n/a | `id` | View |
| POST | `/Users/Edit` | `UsersController#Edit` | Role: Admin | yes | `UserEditRequestDto` | View / RedirectToAction |
| POST | `/Users/Delete/{id}` | `UsersController#Delete` | Role: Admin | yes | `id` | RedirectToAction |
| POST | `/Users/Restore/{id}` | `UsersController#Restore` | Role: Admin | yes | `id` | RedirectToAction |

**ASP0026 check — clean.** `AccountController` carries **no class-level attribute** (`AccountController.cs:12`); `[AllowAnonymous]` is applied per action (`:38,52,90,102,149`) and `[Authorize]` on the two logout actions (`:126,138`). This is the correct arrangement — an earlier revision had `[AllowAnonymous]` on the class, which would have silently defeated those `[Authorize]` attributes. `CultureController` is `[AllowAnonymous]` at class level (`:7`) but contains no `[Authorize]` action, so no conflict. `HomeController` is `[Authorize]` at class level (`:11`) with `[AllowAnonymous]` on `Error` (`:29`) — action-level `AllowAnonymous` correctly wins, which is required because the status-code middleware re-executes that path for anonymous requests.

**Anti-forgery — complete.** Every one of the 21 `[HttpPost]` actions carries `[ValidateAntiForgeryToken]`. No gaps.

**Ownership policy** is enforced imperatively rather than by attribute: `ChangeStatus` and `Cancel` both call `GuardOwnershipAsync` (`ReservationsController.cs:128-138`), which loads the reservation and calls `IAuthorizationService.AuthorizeAsync` with `AuthPolicies.ReservationOwner`, returning `Forbid()` on failure.

---

## 4. Service & Layer Catalogue

| Manager | Responsibility | Dal Interface(s) Injected | Consumed By | Ef*Dal Implementation |
|---|---|---|---|---|
| `GenericManager<TEntity>` | Abstract base supplying active/inactive listing, id lookup, add, update and soft delete for any `ISoftDeletable` entity | `IEntityRepository<TEntity>` | — (base class) | — |
| `OfficeManager` | Office CRUD; adds nothing beyond the generic base | `IOfficeDal` | `OfficesController`, `OfficeListViewComponent`, `CalendarController` | `EfOfficeDal` |
| `DepartmentManager` | Department CRUD; adds nothing beyond the generic base | `IDepartmentDal` | `DepartmentsController`, `DepartmentListViewComponent` | `EfDepartmentDal` |
| `TableManager` | Table CRUD plus office-scoped lookup and DTO projections | `ITableDal` | `TablesController`, `ReservationsController` | `EfTableDal` |
| `UserManager` | User CRUD plus DTO projections, e-mail lookup, and the last-admin guard on deactivate/role-change | `IUserDal` | `UsersController`, `ProfileController`, `AccountController`, `UserPickerViewComponent` | `EfUserDal` |
| `StatusManager` | Read-only status lookup; deliberately does not extend `IGenericService` because statuses are seeded and never edited | `IStatusDal` | `StatusListViewComponent` | `EfStatusDal` |
| `ReservationManager` | Enforces the overlap, capacity and time rules, then persists the reservation and its participants; also status transitions and elapsed-booking completion | `IReservationDal`, `IReservationParticipantDal`, `ITableDal`, `TimeProvider` | `ReservationsController`, `CalendarController`, `HomeController`, `ProfileController`, `AccountController` | `EfReservationDal`, `EfReservationParticipantDal` |
| `AuthManager` | Registration, sign-in, refresh rotation with reuse detection, logout and bulk revocation | `IUserDal`, `IRefreshTokenDal`, `IPasswordHasher`, `ITokenHelper`, `IOptions<JwtOptions>`, `TimeProvider` | `AccountController`, `JwtRefreshMiddleware`, JwtBearer `OnTokenValidated` | `EfUserDal`, `EfRefreshTokenDal` |

**Layer purity verified.** A search for `using Microsoft.EntityFrameworkCore` and `using Microsoft.AspNetCore` across the entire `Business` project returns **no matches** — managers depend only on `DataAccess.Abstract` interfaces. `Core` does not reference `Entity`; `Core/Security/Jwt/ITokenHelper.cs` declares a `TokenSubject` record of primitives precisely so the token helper needs no entity type.

**Wiring verified.** A search for `new *Manager(` / `new Ef*Dal(` across `WebUI` and `Business` returns **no matches**. All 21 registrations live in `WebUI/Extensions/ServiceCollectionExtensions.cs`: nine `I*Dal` pairs (`:39-47`), seven `I*Service` pairs (`:63-69`), `TimeProvider.System`, `IPasswordHasher`, `ITokenHelper` as singletons (`:59-61`), `AuthCookieManager` and `ReservationOwnerHandler` (`:112-113`), plus validators discovered from the assembly containing `TableValidator` with `ServiceLifetime.Scoped` (`:73-74`).

### Layer Dependency Direction

```
Core → Entity → DataAccess → Business → WebUI
```

Project references are transitive: `Entity → Core`, `DataAccess → Entity`, `Business → DataAccess`, `WebUI → Business`. `WebUI.csproj:10` references `Business` alone.

### Request Chain (per feature)

```
controller (constructor-injected) → manager → *Dal interface → Ef*Dal → ReservationDbContext → entity
```

---

## 5. Data Layer

Schema is Code First. `DataAccess/Migrations/20260722231316_InitialCreate.cs` is the authoritative record and every constraint below was cross-checked against it rather than inferred from C# properties.

`ReservationDbContext` (`DataAccess/Concrete/EntityFramework/ReservationDbContext.cs`) exposes nine `DbSet`s and has **no `OnConfiguring`** — the provider and connection string arrive through `AddDbContext` (`ServiceCollectionExtensions.cs:33`). Mapping is Fluent API only, applied by assembly scan (`ReservationDbContext.cs:29`).

### Entities & tables

| Entity | Table | Key properties | Constraints / indexes / seed |
|---|---|---|---|
| `Department` | `Departments` | `Id` int, `Name` string, `IsActive` bool | `Name` required, max 150, **unique index** (`migration:237-241`) |
| `Office` | `Offices` | `Id` int, `Name` string, `IsActive` bool | `Name` required, max 150, **unique index** (`migration:243-247`) |
| `Role` | `Roles` | `Id` int, `Name` string | `Name` required, max 50, unique (`migration:287-290`); **seeded** Admin=1, User=2 (`migration:218`, `RoleConfiguration.cs:18-20`) |
| `Status` | `Statuses` | `Id` int, `Name` string | `Name` required, max 50, unique (`migration:292-296`); **seeded** Pending=1, Approved=2, Cancelled=3, Completed=4 (`migration:227`, `StatusConfiguration.cs:19-23`) culture-neutral, localized at display time |
| `Table` | `Tables` | `Id`, `OfficeId`, `Name`, `Code`, `Capacity` int, `IsActive` | `Code` unique (`migration:298-300`); FK → `Offices` **Restrict** (`migration:86-90`) |
| `User` | `Users` | `Id`, `FirstName`, `LastName`, `Email`, `PhoneNumber?`, `JobTitle?`, `DepartmentId`, `RoleId`, `IsActive`, `PasswordHash` byte[], `PasswordSalt` byte[], `TokenVersion` int | `Email` unique, max 256; `PasswordHash` max 64, `PasswordSalt` max 32 (`UserConfiguration.cs:13-21`); FKs → `Departments`, `Roles` both **Restrict** (`migration:115-125`); `FullName` **excluded from mapping** via `builder.Ignore` (`UserConfiguration.cs:22`) |
| `Reservation` | `Reservations` | `Id`, `UserId`, `TableId`, `StartsAt` DateTime, `EndsAt` DateTime, `StatusId`, `Description?`, `CreatedAt` DateTime | `Description` max 1000; **composite index `(TableId, StartsAt, EndsAt)`** (`migration:276-279`); FKs → `Statuses`, `Tables`, `Users` all **Restrict** (`migration:171-187`) |
| `ReservationParticipant` | `ReservationParticipants` | `Id`, `ReservationId`, `UserId`, `IsActive` | **Unique index `(ReservationId, UserId)`** (`migration:260-264`); FK → `Reservations` **Cascade**, FK → `Users` **Restrict** (`migration:204-214`) |
| `RefreshToken` | `RefreshTokens` | `Id`, `UserId`, `Token`, `ExpiresAt`, `CreatedAt`, `CreatedByIp?`, `RevokedAt?`, `ReplacedByToken?` | `Token` required max 88, **unique** (`migration:249-253`); FK → `Users` **Cascade** (`migration:146-150`); `IsExpired`/`IsUsable` are **methods, not properties**, so EF never attempts to map them (`RefreshToken.cs:20,22`) |

`Restrict` on every lookup FK is deliberate and consistent with the soft-delete model: rows are deactivated, never removed, so a historical reservation always resolves its office, table and user. Only the two genuinely owned relationships cascade — a reservation's participants, and a user's refresh tokens.

### Reservation overlap model

`Reservation.StartsAt` and `EndsAt` are **single `DateTime` values**; date and time are not stored separately. This is what makes the overlap predicate expressible as one comparison, and it lets the calendar endpoint hand FullCalendar an ISO timestamp without reassembly. The intent is documented on the entity (`Reservation.cs:13-17`).

The query (`EfReservationDal.cs:86-100`) filters by table, excludes cancelled rows, optionally excludes the reservation being edited, and tests `r.StartsAt < endsAt && startsAt < r.EndsAt` — **half-open intervals**, so `[09:00, 10:00)` and `[10:00, 11:00)` do not overlap. The composite index `(TableId, StartsAt, EndsAt)` exists to serve exactly this predicate. `DataAccess.Tests` pins all nine boundary cases against real SQL.

### Read DTOs (Entity/DTOs) & their source queries

| DTO | Fields | Produced By |
|---|---|---|
| `TableDto` | `Id`, `OfficeId`, `OfficeName`, `Name`, `Code`, `Capacity`, `IsActive` | `EfTableDal.GetTableDtosAsync()` (`EfTableDal.cs:15-32`) |
| `UserDto` | `Id`, `FirstName`, `LastName`, `Email`, `PhoneNumber`, `JobTitle`, `DepartmentId`, `DepartmentName`, `RoleName`, computed `FullName` | `EfUserDal.ProjectToDto()` via `GetUserDtosAsync` / `GetUserDtoByIdAsync` (`EfUserDal.cs:44-60`) |
| `ReservationDto` | `Id`, `UserId`, `UserFullName`, `TableId`, `TableName`, `OfficeName`, `StartsAt`, `EndsAt`, `StatusId`, `StatusName`, `Description`, `CreatedAt`, `ParticipantCount` | `EfReservationDal.GetReservationDtosByUserAsync()` (`EfReservationDal.cs:15-40`) |
| `CalendarEventDto` | `Id`, `Title`, `Start`, `End`, `OfficeName`, `TableName`, `OwnerFullName`, `StatusName`, `StatusId`, `Description`, `IsOwn` | `EfReservationDal.GetCalendarEventsAsync()` (`EfReservationDal.cs:42-84`) |
| `LoginDto`, `RegisterDto`, `AuthTokensDto`, `ReservationRequestDto` | write-side shapes | Bound by `AccountController` / `ReservationsController`; `ReservationRequestDto` never carries the owner id — it comes from the principal |

---

## 6. Auth & Wiring Model

**Scheme: JWT access + refresh tokens carried in HttpOnly/Secure/SameSite=Strict cookies, validated by the JwtBearer handler.** A server-rendered MVC app cannot attach an `Authorization` header to ordinary link navigation, and keeping tokens in JavaScript-reachable storage would expose them to XSS; the cookie is therefore the transport and `OnMessageReceived` lifts the token out of it.

### Sign-in flow

`AccountController.Login` (`AccountController.cs:51-87`) validates the `LoginDto`, then calls `AuthManager.LoginAsync` (`AuthManager.cs:74-92`). The manager loads the user with its role, then runs `Pbkdf2PasswordHasher.Verify` (`AuthManager.cs:84`). Verification is executed even when the lookup fails, so a missing account and a wrong password take comparable time and cannot be told apart — a deliberate account-enumeration defence documented at `AuthManager.cs:81-83`. A single generic `AuthenticationFailedException` covers every failure path (`AuthenticationFailedException.cs:9-14`).

On success `IssueTokensAsync` (`AuthManager.cs:180-211`) calls `JwtTokenHelper.CreateAccessToken` with a `TokenSubject` carrying user id, e-mail, full name, role and token version, persists a new `RefreshToken` row, and `AccountController` hands the pair to `AuthCookieManager.Write` (`AuthCookieManager.cs:18-39`).

Passwords are **PBKDF2-HMAC-SHA256, 210,000 iterations, 128-bit salt, 256-bit hash** (`Pbkdf2PasswordHasher.cs:11-14`), implemented on the BCL with no third-party dependency, and compared with `CryptographicOperations.FixedTimeEquals` (`:35`).

### Request validation path

```
Request → JwtRefreshMiddleware → UseAuthentication → OnMessageReceived (cookie → token)
        → OnTokenValidated (token_version vs database) → UseAuthorization
```

`JwtRefreshMiddleware` is registered at `Program.cs:54`, **before** `UseAuthentication()` at `:56` — the ordering is required and is called out in a comment at `:53`. When the access cookie is absent but a refresh cookie is present, it exchanges the pair, writes new cookies and stashes the fresh token in `HttpContext.Items` (`JwtRefreshMiddleware.cs:38-50`); `AuthCookieManager.ReadAccessToken` prefers that in-request value over the cookie the browser has not yet been told about (`AuthCookieManager.cs:57-68`). A rejected refresh clears the cookies and lets the request continue anonymously (`JwtRefreshMiddleware.cs:52-58`).

Cookie flags are HttpOnly, Secure and SameSite=Strict on both cookies and on the delete options (`AuthCookieManager.cs:20-22, 31-33, 44-46`). The access cookie's `Expires` is set to the token's own expiry (`:26`) — letting the browser drop it is precisely what triggers the silent refresh.

### Revocation model

Three mechanisms, layered:

1. **Rotation** — every refresh marks the presented token revoked and records `ReplacedByToken` (`AuthManager.cs:127-128`).
2. **Reuse detection** — presenting an already-rotated token is treated as theft: `RevokeAllAsync` is called for that user and the exception is thrown (`AuthManager.cs:104-110`).
3. **Token version** — `RevokeAllAsync` bulk-revokes refresh tokens and increments `User.TokenVersion` (`AuthManager.cs:155-167`). The version is written into every access token as a claim and re-checked against the database on **every request** in `OnTokenValidated` (`ServiceCollectionExtensions.cs:143-164`), so a revoked session stops working before its 15-minute access token would have expired. Missing or unparseable claims fail the token outright (`:152`).

`OnChallenge` (`:166-177`) redirects browser navigation to `/Account/Login?returnUrl=…` instead of returning a bare 401; `OnForbidden` (`:178-187`) redirects to `/Account/AccessDenied`. Both check for `X-Requested-With: XMLHttpRequest` so AJAX callers still receive status codes (`:221-225`).

### Authorization map

| Controller | Requirement | Declared At |
|---|---|---|
| `TablesController` | Role: Admin | `TablesController.cs:9` |
| `OfficesController` | Role: Admin | `OfficesController.cs:9` |
| `DepartmentsController` | Role: Admin | `DepartmentsController.cs:9` |
| `UsersController` | Role: Admin | `UsersController.cs:9` |
| `HomeController` | Authenticated (`Error` anonymous) | `HomeController.cs:11`, `:29` |
| `CalendarController` | Authenticated | `CalendarController.cs:9` |
| `ReservationsController` | Authenticated + `ReservationOwner` on mutations | `ReservationsController.cs:13`, `:128-138` |
| `ProfileController` | Authenticated, self-scoped | `ProfileController.cs:11`, `:40`, `:52` |
| `AccountController` | Per-action | `AccountController.cs:38,52,90,102,126,138,149` |
| `CultureController` | Anonymous | `CultureController.cs:7` |

`ReservationOwnerHandler` (`WebUI/Authorization/ReservationOwnerHandler.cs:14-27`) succeeds when the principal is Admin or owns the resource. `ProfileController` never takes an id from the URL — both `Edit` overloads resolve the user from `User.GetRequiredUserId()` (`:40`, `:52`), which removes the IDOR surface entirely rather than guarding it.

### Privilege-escalation defence

As of the 2026-07-24 remediation (finding 4), the admin and profile write flows bind **request DTOs**, not EF entities. `UserEditRequestDto` and `ProfileEditRequestDto` carry no `PasswordHash`, `PasswordSalt`, `TokenVersion` or `IsActive` field, so those are absent from the model-binding surface entirely — a crafted form cannot reach them even if the controller's copy step were later changed. `ProfileEditRequestDto` additionally omits `Email` and `RoleId`, so a standard user cannot change their address or promote themselves. The controllers still load the stored entity and copy only the DTO's fields onto it. Verified live: injecting `PasswordHash`/`TokenVersion`/`IsActive` into `Users/Edit` changed none of them.

---

## 7. External Dependencies

All versions are declared centrally in `Directory.Packages.props`; **verified that no `PackageReference` carries a `Version` attribute.**

| Purpose | Package | Version | Referenced By | Notes |
|---|---|---|---|---|
| ORM | `Microsoft.EntityFrameworkCore` | 10.0.10 | `Core`, `DataAccess` | `Core` needs it for `EfEntityRepositoryBase` |
| ORM (provider) | `Microsoft.EntityFrameworkCore.SqlServer` | 10.0.10 | `DataAccess` | Correctly absent from `Core`/`Entity`/`Business` |
| Migrations tooling | `Microsoft.EntityFrameworkCore.Design` | 10.0.10 | `DataAccess` | `PrivateAssets=all` — not in the runtime graph |
| Validation | `FluentValidation` | 12.1.1 | `Business`, `WebUI` | |
| Validation DI | `FluentValidation.DependencyInjectionExtensions` | 12.1.1 | `WebUI` | Version parity with core — no drift |
| Options | `Microsoft.Extensions.Options` | 10.0.10 | `Core`, `Business` | Not an ASP.NET Core package; layering respected |
| Auth | `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.10 | `WebUI` | |
| JWT | `Microsoft.IdentityModel.JsonWebTokens` | 8.21.0 | `Core` | Standalone package, so `Core` stays framework-agnostic |
| Localization | `Microsoft.Extensions.Localization.Abstractions` | 10.0.10 | **nobody** | Declared at `Directory.Packages.props:17` but referenced by no project — see finding 7 |
| Test | `Microsoft.NET.Test.Sdk` / `xunit.v3` / `xunit.runner.visualstudio` | 18.8.1 / 3.2.2 / 3.1.5 | all three test projects | |
| Mocking / assertions | `NSubstitute` / `Shouldly` | 6.0.0 / 4.3.0 | `Business.Tests`, `WebUI.Tests` / all three | `DataAccess.Tests` needs no mocking |
| SQLite (tests only) | `Microsoft.EntityFrameworkCore.Sqlite` + `SQLitePCLRaw.bundle_e_sqlite3` | 10.0.10 / 3.0.4 | `DataAccess.Tests` | Bundle pinned above the vulnerable transitive 2.1.11 (GHSA-2m69-gcr7-jv3q) |

Front-end assets are vendored, not packaged: Bootstrap 5.3.8, Bootstrap Icons 1.13.1, FullCalendar 6.1.19, Tom Select 2.4.3 under `WebUI/wwwroot/vendor`. No CDN reference, no jQuery, no Node build step.

---

## 8. Risk Matrix

| # | Finding | Evidence (file:line) | Tag | Impact | Remediation Effort |
|---|---|---|---|---|---|
| 1 | ✅ **Resolved.** Uncaught exceptions produced an empty HTTP 500 — `UseExceptionHandler()` was registered parameterless (no re-execute path) outside `UseStatusCodePagesWithReExecute`, so the exception unwound past the status-code middleware and no body was written. **Fix:** single `UseExceptionHandler("/Home/Error")` for all environments + status mapping in `GlobalExceptionHandler.StatusCodeFor`. Re-verified live: `GET /Offices/Edit/99999` → **404, 2,474-byte themed body** | fixed in `WebUI/Program.cs:30-41`, `WebUI/Infrastructure/GlobalExceptionHandler.cs:37-53` | Confirmed | High | Low |
| 2 | ✅ **Resolved.** `ChangeStatus` accepted an unvalidated `statusId` written straight to the entity, so an arbitrary integer reached the foreign key. **Fix:** `ChangeStatusAsync` now rejects any id outside the seeded status set with `NotFoundException` before any DAL call. Re-verified live: `statusId=999` → 404 with the row unchanged; `statusId=2` → 302 with the row updated | fixed in `Business/Concrete/ReservationManager.cs:132-158` | Confirmed | Medium | Low |
| 3 | ✅ **Resolved.** Concrete test gaps — `TableManager`, `UserManager`, `StatusManager` and three of four custom-query DALs were untested. **Fix:** 43 tests added (144 → 187, all passing) covering those managers, `EfUserDal`/`EfTableDal`/`EfRefreshTokenDal`/`EfReservationParticipantDal`, `GlobalExceptionHandler` status mapping, and the `ChangeStatus` cases above | added `tests/Business.Tests/Concrete/{Table,User,Status}ManagerTests.cs`, `tests/DataAccess.Tests/{EfUserDal,EfTableDal,EfRefreshTokenAndParticipantDal}Tests.cs`, `tests/WebUI.Tests/Infrastructure/GlobalExceptionHandlerTests.cs` | Confirmed | Medium | Medium |
| 4 | ✅ **Resolved.** Admin CRUD bound EF entities directly (`Table`, `Office`, `Department`, `User`), leaving password material and `IsActive` on the model-binding surface. **Fix:** each write flow now binds a request DTO carrying only editable fields (`OfficeRequestDto`, `DepartmentRequestDto`, `TableRequestDto`, `UserEditRequestDto`, `ProfileEditRequestDto`); controllers load the stored row and copy the whitelist onto it. Re-verified live: injecting `PasswordHash`/`PasswordSalt`/`TokenVersion`/`IsActive` into the admin `Users/Edit` POST left all four unchanged and the admin could still sign in | fixed in `Entity/DTOs/*RequestDto.cs`, `WebUI/Controllers/{Tables,Offices,Departments,Users,Profile}Controller.cs` | Confirmed | Medium | Medium |
| 5 | No CI pipeline and no application `Dockerfile` — only the database is containerised, so nothing enforces build/test on push and the app has no reproducible deployment artefact | `docker-compose.yml:1-24`; no `.github/`, `azure-pipelines.yml`, `.gitlab-ci.yml` or `Dockerfile` found | Confirmed | Medium | Medium |
| 6 | ✅ **Resolved.** An administrator could demote or deactivate the last remaining administrator, locking everyone out of the admin screens. **Fix:** `UserManager.DeactivateAsync`/`UpdateAsync` now reject a change that would leave zero active admins (`ConflictException` → `Error_LastAdmin`), backed by `IUserDal.CountActiveAdminsAsync`. Re-verified live: deactivating and demoting the sole admin were both rejected with the row unchanged | fixed in `Business/Concrete/UserManager.cs:39-79`, `DataAccess/Concrete/EntityFramework/EfUserDal.cs:44-49` | Confirmed | Medium | Low |
| 7 | `Microsoft.Extensions.Localization.Abstractions` is declared as a `PackageVersion` but referenced by no project — dead dependency declaration | `Directory.Packages.props:17`; no matching `PackageReference` in any `.csproj` | Confirmed | Low | Low |
| 8 | `AddViewLocalization()` and `AddDataAnnotationsLocalization()` are dead configuration — views localize through the static `Ui.T` ResourceManager helper and the codebase has no DataAnnotations validation attributes | `WebUI/Program.cs:17-18` vs `WebUI/Resources/Ui.cs:18-21` | Confirmed | Low | Low |
| 9 | `appsettings.json` carries a stale comment stating secrets come from User Secrets; the app reads `.env` and the `UserSecretsId` has been removed from the project | `WebUI/appsettings.json:10` vs `WebUI/Extensions/DotEnvExtensions.cs`, `WebUI/WebUI.csproj` | Confirmed | Low | Low |
| 10 | Development silently generates a per-run JWT signing key when none is configured. Intentional (zero-setup), but every restart invalidates all sessions and the symptom looks like a defect to a developer | `WebUI/Extensions/ServiceCollectionExtensions.cs:89-101` | Confirmed | Low | Low |
| 11 | `ReservationsController.Create` (GET) uses `DateTime.Now` directly instead of the injected `TimeProvider` used everywhere else, leaving the default form values untestable | `WebUI/Controllers/ReservationsController.cs:47-48` | Confirmed | Low | Low |
| 12 | No administrator-facing user creation — `UsersController` exposes Index/Inactive/Edit/Delete/Restore but no `Create`, so the only route to an account is self-registration | `WebUI/Controllers/UsersController.cs:21-79` (full action set; no `Create`) | Confirmed | Low | Medium |
| 13 | Logging is console-only; no structured sink, correlation id enrichment or log persistence is configured, so production diagnostics rely on captured stdout | `WebUI/Program.cs:16-26` (service registration block contains no logging configuration); `WebUI/appsettings.json:2-7` sets levels only | Confirmed | Low | Medium |

### Remediation (2026-07-24)

The three priority findings were fixed in a follow-up pass, each with tests and a live re-verification:

- **Finding 1 — exception handling.** `WebUI/Program.cs` now registers a single `app.UseExceptionHandler("/Home/Error")` in every environment (HSTS moved to the production-only branch, the parameterless call removed). `GlobalExceptionHandler` gained `StatusCodeFor`, mapping `NotFoundException`→404, `ConflictException`→409, `AuthenticationFailedException`→401, other `BusinessException`→400, everything else→500, then returning false so the request re-executes against the themed page. Live check: an uncaught `NotFoundException` now returns `404` with a full HTML body instead of an empty `500`.
- **Finding 2 — status validation.** `ReservationManager.ChangeStatusAsync` validates `statusId` against `{ Pending, Approved, Cancelled, Completed }` and throws `NotFoundException(nameof(Status), statusId)` before loading or writing, so an invalid id can never reach the foreign key. Live check: `statusId=999` is rejected with 404 and the row is untouched.
- **Finding 3 — test coverage.** 43 tests added, suite now **187, all green**: `TableManagerTests`, `UserManagerTests`, `StatusManagerTests`; `EfUserDalTests`, `EfTableDalTests`, `EfRefreshTokenDalTests`, `EfReservationParticipantDalTests` (SQLite); `GlobalExceptionHandlerTests`; and the `ChangeStatus` accept/reject cases in `ReservationManagerTests`.

A second remediation pass (2026-07-24) closed findings 4 and 6, bringing the suite to **208 tests, all green**:

- **Finding 4 — request DTOs for admin CRUD.** Five write DTOs were added under `Entity/DTOs` (`OfficeRequestDto`, `DepartmentRequestDto`, `TableRequestDto`, `UserEditRequestDto`, `ProfileEditRequestDto`), each carrying only editable fields — password material, `TokenVersion` and `IsActive` are absent, so they cannot be reached through model binding at all. The five validators now target the DTOs; `ProfileValidator` was split out because the profile form has no email/role fields. Controllers load the stored entity and copy the whitelist onto it. Live check: injecting `PasswordHash`/`TokenVersion`/`IsActive` into `Users/Edit` changed none of them. 14 tests added (validator tests retargeted, `UsersControllerTests` added).
- **Finding 6 — last-admin protection.** `Role.AdminId`/`UserId` constants added; `IUserDal.CountActiveAdminsAsync` counts active admins; `UserManager.DeactivateAsync`/`UpdateAsync` reject a change that would leave none, throwing `ConflictException` (`Error_LastAdmin`, localized tr/en). `UsersController` surfaces it as a form error / danger banner. Live check: deactivating and demoting the sole admin were both rejected. 8 manager + 2 DAL tests added.

### Areas assessed as clean

- **No committed secrets.** `appsettings.json` holds only non-sensitive settings; the connection string is derived at runtime from `.env` (gitignored) or environment variables.
- **Anti-forgery is complete** — all 21 `[HttpPost]` actions carry `[ValidateAntiForgeryToken]`.
- **Effective authorization is correct** — no `[AllowAnonymous]`/`[Authorize]` class-vs-action conflict remains (ASP0026 clean).
- **Cookies** are HttpOnly + Secure + SameSite=Strict on write and delete.
- **Production start-up fails fast** on a missing connection string or a signing key shorter than 32 characters.
- **Layer boundaries hold** — `Business` references no EF Core or ASP.NET Core type; `Core` does not reference `Entity`.
- **No `new`-based wiring** anywhere in `WebUI` or `Business`.
- **Central Package Management** is enforced; no `PackageReference` carries a `Version`.
- **Dependency freshness** — every component is at or above the baseline; the one known transitive advisory is explicitly pinned out.

### Test coverage detail (after remediation — 208 tests)

| Project | Files | Tests | Covers |
|---|---|---|---|
| `Business.Tests` | 11 | 127 | `AuthManager` (19), `ReservationManager` (23, incl. `ChangeStatus` accept/reject), `TableManager` (3), **`UserManager` (12, incl. last-admin guard)**, `StatusManager` (1), `GenericManager` via `OfficeManager` (7), all validators incl. **`ProfileValidator` and `RoleId` checks** (39), `Pbkdf2PasswordHasher` (6), `JwtTokenHelper` (3), resource resolution in both cultures (4) |
| `DataAccess.Tests` | 5 | 42 | `EfReservationDal` (24), `EfUserDal` (10, incl. **`CountActiveAdminsAsync`**), `EfTableDal` (4), `EfRefreshTokenDal` (2), `EfReservationParticipantDal` (2). Uses **SQLite** (`SqliteTestFixture.cs:19-30`), not the InMemory provider, so LINQ is genuinely translated |
| `WebUI.Tests` | 6 | 39 | `ReservationOwnerHandler` (4), `ClaimsPrincipalExtensions` (8), `AuthCookieManager` (5), `ReservationsController` (7), `GlobalExceptionHandler` (10), **`UsersController` (5 — DTO validation, field whitelist, last-admin error)** |

Bold entries were added in the second remediation pass. **Still not covered** (open items, unchanged in priority): `AccountController`, `ProfileController`, `TablesController`, `OfficesController`, `DepartmentsController`, `CalendarController`, `CultureController`, `HomeController`; `JwtRefreshMiddleware`, `DotEnvExtensions`, `Ui.StatusName`/`StatusColor`. A WebApplicationFactory-based integration test for `AccountController` and `JwtRefreshMiddleware` would be the natural next step.

`xUnit1051` is suppressed in all three test projects, each with a written justification in the `.csproj` (`Business.Tests.csproj:6-8`, `DataAccess.Tests.csproj:6-8`, `WebUI.Tests.csproj:6-7`). The suppressions are narrow and justified.

---

## 9. Handoff Notes

Out of scope for this audit, flagged for follow-up:

- **Finding 1 is a live defect, not a style issue.** It was reproduced against a running instance and affects every unhandled exception in both Development and Production. It should be triaged before the other items.
- **Time-zone semantics** are not covered here. `Reservation.StartsAt`/`EndsAt` store local wall-clock time while `CreatedAt` and all token timestamps are UTC. This is coherent for a single-country internal tool but would need review before multi-region use.
- **Load and index behaviour** were not measured. The composite index on `(TableId, StartsAt, EndsAt)` is present and matches the overlap predicate, but no query plan was captured.
- **Front-end asset provenance** was not verified beyond file presence. The four vendored libraries carry no integrity manifest, so a refresh cannot currently be checked against upstream hashes.
- **`.env` was deliberately not read**, per the audit constraints. Expected keys were taken from `.env.example` only.
