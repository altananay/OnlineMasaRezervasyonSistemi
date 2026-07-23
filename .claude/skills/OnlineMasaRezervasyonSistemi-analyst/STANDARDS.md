# OnlineMasaRezervasyonSistemi — Application Analyst Standards

> **Supporting reference for [SKILL.md](SKILL.md).** Extends its Role, Project Context, and Constraints sections.
> This file adds output templates, syntax rules, and the File Creation Validation Checklist. Load it only when generating or validating the output files — SKILL.md's Procedure links here at the point it's needed.

Reference templates for producing `online-masa-rezervasyon.html` and `online-masa-rezervasyon.md`.
Replace ALL placeholder labels with actual content from analysis — templates are starting points only.

> **CRITICAL FILE RULE**: Always **overwrite** output files completely — **NEVER append**.
> If a file already exists, replace its entire contents in one write operation. Appending produces duplicate document structures that break rendering.

---

## Output Template

### `online-masa-rezervasyon.html`

Use this scaffold. Replace all `{{PLACEHOLDER}}` values with real content found during analysis.

```html
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="UTF-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1.0" />
  <title>OnlineMasaRezervasyonSistemi — Application Audit</title>
  <script src="https://cdn.jsdelivr.net/npm/mermaid/dist/mermaid.min.js"></script>
  <style>
    *, *::before, *::after { box-sizing: border-box; }
    body { font-family: system-ui, sans-serif; margin: 0; background: #0d1117; color: #c9d1d9; line-height: 1.6; }
    nav { position: sticky; top: 0; background: #161b22; border-bottom: 1px solid #30363d; padding: 0.75rem 1.5rem; display: flex; gap: 1.5rem; flex-wrap: wrap; z-index: 100; }
    nav a { color: #58a6ff; text-decoration: none; font-size: 0.875rem; }
    nav a:hover { text-decoration: underline; }
    main { max-width: 1100px; margin: 0 auto; padding: 2rem 1.5rem; }
    h1 { font-size: 1.75rem; border-bottom: 1px solid #30363d; padding-bottom: 0.5rem; }
    h2 { font-size: 1.25rem; margin-top: 2.5rem; border-left: 3px solid #58a6ff; padding-left: 0.75rem; }
    h3 { font-size: 1rem; color: #8b949e; }
    table { width: 100%; border-collapse: collapse; margin: 1rem 0; font-size: 0.875rem; }
    th { background: #161b22; color: #8b949e; text-align: left; padding: 0.5rem 0.75rem; border: 1px solid #30363d; }
    td { padding: 0.5rem 0.75rem; border: 1px solid #30363d; vertical-align: top; }
    tr:nth-child(even) { background: #161b22; }
    .badge { display: inline-block; padding: 0.15rem 0.5rem; border-radius: 4px; font-size: 0.75rem; font-weight: 600; }
    .high   { background: #3d1c1c; color: #f85149; }
    .medium { background: #2d2008; color: #e3b341; }
    .low    { background: #0d2216; color: #3fb950; }
    .none   { background: #21262d; color: #8b949e; }
    .authed { background: #12213d; color: #58a6ff; }
    .admin  { background: #2d1a3d; color: #bc8cff; }
    .policy { background: #1a2f2f; color: #39c5cf; }
    pre.mermaid { background: #161b22; border: 1px solid #30363d; border-radius: 6px; padding: 1rem; overflow-x: auto; }
    details summary { cursor: pointer; font-weight: 600; padding: 0.5rem 0; color: #58a6ff; }
    details[open] summary { margin-bottom: 0.5rem; }
    :focus-visible { outline: 2px solid #58a6ff; outline-offset: 2px; }
    @media (prefers-reduced-motion: reduce) { * { transition: none !important; } }
  </style>
</head>
<body>
  <nav aria-label="Report sections">
    <a href="#summary">Summary</a>
    <a href="#stack">Tech Stack</a>
    <a href="#controllers">Controllers</a>
    <a href="#services">Services</a>
    <a href="#data">Data Layer</a>
    <a href="#auth">Auth &amp; Wiring</a>
    <a href="#dependencies">External Dependencies</a>
    <a href="#risks">Risk Matrix</a>
    <a href="#handoff">Handoff Notes</a>
  </nav>

  <main>
    <h1>OnlineMasaRezervasyonSistemi — Application Audit</h1>
    <p><strong>Project:</strong> OnlineMasaRezervasyonSistemi &nbsp;|&nbsp; <strong>Generated:</strong> {{DATE}}</p>

    <section id="summary">
      <h2>1. Executive Summary</h2>
      <p>{{One-paragraph overview of the system and overall risk posture. Call out the top 3 priority findings.}}</p>
    </section>

    <section id="stack">
      <h2>2. Tech Stack</h2>
      <table>
        <thead><tr><th>Component</th><th>Version</th><th>Notes</th></tr></thead>
        <tbody>
          <tr><td>.NET</td><td>{{version}}</td><td>{{source: Directory.Build.props / global.json}}</td></tr>
          <tr><td>ASP.NET Core MVC</td><td>{{version}}</td><td>{{Razor views, AddControllersWithViews only}}</td></tr>
          <tr><td>Entity Framework Core</td><td>{{version}}</td><td>{{Code First, migrations present}}</td></tr>
          <tr><td>EF Core SQL Server provider</td><td>{{version}}</td><td>{{notes}}</td></tr>
          <tr><td>FluentValidation</td><td>{{version}}</td><td>{{core + DependencyInjectionExtensions, version parity}}</td></tr>
          <tr><td>JwtBearer / IdentityModel</td><td>{{versions}}</td><td>{{notes}}</td></tr>
          <tr><td>Test stack</td><td>{{versions}}</td><td>{{xunit.v3 / NSubstitute / Shouldly}}</td></tr>
          <tr><td>Front-end assets</td><td>{{versions}}</td><td>{{vendored under wwwroot/vendor, no CDN, no jQuery}}</td></tr>
        </tbody>
      </table>
    </section>

    <section id="controllers">
      <h2>3. Controller/Action Inventory</h2>
      <h3>Controllers (<code>WebUI/Controllers</code>)</h3>
      <table>
        <thead><tr><th>Verb</th><th>Route</th><th>Handler</th><th>Auth</th><th>Anti-forgery</th><th>Bound Model</th><th>Returns</th></tr></thead>
        <tbody>
          <tr>
            <td>{{GET/POST}}</td>
            <td><code>{{/Controller/Action/{id?}}}</code></td>
            <td>{{ClassName#Action}}</td>
            <td><span class="badge authed">{{Authenticated}}</span></td>
            <td>{{yes / n-a}}</td>
            <td>{{DTO/entity type or —}}</td>
            <td>{{View / RedirectToAction / Json / Forbid}}</td>
          </tr>
        </tbody>
      </table>
      <p><em>Routing is entirely convention-based via the single route registered in Program.cs (<code>{controller=Home}/{action=Index}/{id?}</code>) — there is no attribute routing. The Auth column must state the <strong>effective</strong> requirement after resolving class-level and action-level attributes together.</em></p>
    </section>

    <section id="services">
      <h2>4. Service &amp; Layer Catalogue</h2>
      <table>
        <thead><tr><th>Manager</th><th>Responsibility</th><th>Dal Interface(s) Injected</th><th>Consumed By</th><th>Ef*Dal Implementation</th></tr></thead>
        <tbody>
          <tr><td>{{XManager}}</td><td>{{one sentence}}</td><td>{{IXDal}}</td><td>{{ControllerName(s)}}</td><td>{{EfXDal}}</td></tr>
        </tbody>
      </table>
      <h3>Layer Dependency Direction</h3>
      <pre class="mermaid">
graph LR
  Core --> Entity --> DataAccess --> Business --> WebUI
      </pre>
      <h3>Request Chain (per feature)</h3>
      <pre class="mermaid">
graph TD
  C1["{{ControllerName}} (constructor-injected)"]
  S1[{{ManagerName}}]
  P1[{{IXDal interface}}]
  A1[{{EfXDal}}]
  D1[ReservationDbContext]
  E1[{{EntityName}}]
  C1 --> S1
  S1 --> P1
  P1 -.implemented by.-> A1
  A1 --> D1
  D1 --> E1
      </pre>
    </section>

    <section id="data">
      <h2>5. Data Layer</h2>
      <p><em>Schema is defined Code First. <code>DataAccess/Migrations/</code> is the authoritative record — cross-check every column type and constraint against it rather than inferring from C# properties alone.</em></p>
      <details open>
        <summary>Entities &amp; tables</summary>
        <table>
          <thead><tr><th>Entity</th><th>Table</th><th>Property</th><th>CLR Type</th><th>Constraint / Index / Seed</th></tr></thead>
          <tbody>
            <tr><td>{{Table}}</td><td>{{Tables}}</td><td>{{Code}}</td><td>{{string}}</td><td>{{required, max 50, unique index — cite file:line}}</td></tr>
          </tbody>
        </table>
      </details>
      <details>
        <summary>Read DTOs (Entity/DTOs) &amp; their source queries</summary>
        <table>
          <thead><tr><th>DTO</th><th>Fields</th><th>Produced By</th></tr></thead>
          <tbody>
            <tr><td>{{TableDto}}</td><td>{{fields}}</td><td>{{EfTableDal.GetTableDtosAsync(), file:line}}</td></tr>
          </tbody>
        </table>
      </details>
      <details>
        <summary>Reservation overlap model</summary>
        <p>{{Explain that StartsAt/EndsAt are single DateTime values, that intervals are half-open, and cite the query in EfReservationDal.HasOverlapAsync plus the supporting composite index.}}</p>
      </details>
    </section>

    <section id="auth">
      <h2>6. Auth &amp; Wiring Model</h2>
      <p>{{State the scheme plainly: JWT access + refresh tokens carried in HttpOnly/Secure/SameSite=Strict cookies, validated by JwtBearer.}}</p>
      <h3>Sign-in Flow</h3>
      <pre class="mermaid">
sequenceDiagram
  participant Client
  participant AccountController
  participant AuthManager
  participant Pbkdf2PasswordHasher
  participant JwtTokenHelper
  participant AuthCookieManager
  Client->>AccountController: POST /Account/Login
  AccountController->>AuthManager: LoginAsync(LoginDto)
  AuthManager->>Pbkdf2PasswordHasher: Verify(password, hash, salt)
  Pbkdf2PasswordHasher-->>AuthManager: match / no match
  AuthManager->>JwtTokenHelper: CreateAccessToken(TokenSubject)
  JwtTokenHelper-->>AuthManager: AccessToken
  AuthManager-->>AccountController: AuthTokensDto
  AccountController->>AuthCookieManager: Write(response, tokens)
  AccountController-->>Client: 302 with HttpOnly cookies
      </pre>
      <h3>Request Validation Path</h3>
      <pre class="mermaid">
graph LR
  R[Request] --> M[JwtRefreshMiddleware]
  M --> A[UseAuthentication]
  A --> O1[OnMessageReceived: cookie to token]
  O1 --> O2[OnTokenValidated: token_version vs database]
  O2 --> Z[UseAuthorization]
      </pre>
      <h3>Revocation Model</h3>
      <p>{{Describe refresh rotation, reuse detection, and how TokenVersion invalidates access tokens that have not yet expired. Cite AuthManager.RefreshAsync and RevokeAllAsync with file:line.}}</p>
      <h3>Authorization Map</h3>
      <table>
        <thead><tr><th>Controller</th><th>Requirement</th><th>Declared At</th></tr></thead>
        <tbody>
          <tr><td>{{TablesController}}</td><td><span class="badge admin">{{Role: Admin}}</span></td><td><code>{{file:line}}</code></td></tr>
        </tbody>
      </table>
      <h3>Dependency Injection</h3>
      <p>{{Confirm every I*Dal / I*Service pair is registered in ServiceCollectionExtensions, and that no controller or ViewComponent instantiates a dependency with `new`. Cite 2-3 examples with file:line. Report any exception as a finding.}}</p>
    </section>

    <section id="dependencies">
      <h2>7. External Dependencies</h2>
      <p><em>All versions are declared centrally in <code>Directory.Packages.props</code>. A <code>Version</code> attribute on any <code>PackageReference</code> is a finding.</em></p>
      <table>
        <thead><tr><th>Purpose</th><th>Package</th><th>Version</th><th>Referenced By</th><th>Notes</th></tr></thead>
        <tbody>
          <tr><td>{{ORM}}</td><td>{{Microsoft.EntityFrameworkCore}}</td><td>{{version}}</td><td>{{projects}}</td><td>{{notes}}</td></tr>
        </tbody>
      </table>
    </section>

    <section id="risks">
      <h2>8. Risk Matrix</h2>
      <table>
        <thead><tr><th>#</th><th>Finding</th><th>Evidence</th><th>Tag</th><th>Impact</th><th>Effort</th></tr></thead>
        <tbody>
          <tr>
            <td>1</td>
            <td>{{Finding — concise noun phrase}}</td>
            <td><code>{{path/to/file.cs:line}}</code></td>
            <td>Confirmed</td>
            <td><span class="badge high">High</span></td>
            <td><span class="badge high">High</span></td>
          </tr>
        </tbody>
      </table>
    </section>

    <section id="handoff">
      <h2>9. Handoff Notes</h2>
      <p>{{None. | List of out-of-scope findings and the target agent for each.}}</p>
    </section>
  </main>

  <script>mermaid.initialize({ startOnLoad: true, theme: 'dark' });</script>
</body>
</html>
```

**Rules for HTML output:**
- `<!DOCTYPE html>` must appear exactly once.
- All Mermaid diagrams must use `<pre class="mermaid">` blocks — never `<div>` or `<script>` tags.
- No inline `style=""` attributes on content elements; use the stylesheet classes above.
- Every `<section>` must have a matching `<a href>` in `<nav>`.
- Severity badges must use exactly the CSS classes `high`, `medium`, or `low`.
- Auth badges must use `none` (anonymous), `authed` (authenticated), `admin` (role-restricted) or `policy` (resource policy). Never report an action as unprotected without confirming both class-level and action-level attributes.
- `lang` attribute on `<html>` is required.

---

## Syntax Rules

### Rule 1 — Route Accuracy
There is no attribute routing in this codebase. Always derive the route from the single convention route in `Program.cs` (`{controller=Home}/{action=Index}/{id?}`) combined with the controller's class name (minus the `Controller` suffix) and the action method name. Example: `TablesController.Create()` → `/Tables/Create`. Never invent a `[Route]`-style path that isn't backed by an actual attribute.

### Rule 2 — Model/DTO Names
Use the simple class name only (no namespace prefix) in tables. If the action takes no bound parameter, write `—`. If the action binds primitives (`int id`, `int statusId`), name the parameters directly rather than writing a type name.

### Rule 3 — Evidence Citations
All `Confirmed` findings must cite `ClassName.cs:lineNumber`. All `Inferred` findings must state the basis, e.g. `Inferred from the absence of any workflow file under .github/`. Never cite a file you have not read.

### Rule 4 — Mermaid Diagram Node Names
Use the actual C# class simple name (no namespace). Do not invent node names that don't exist in the codebase. If a manager has no further dependency, omit the arrow rather than adding a placeholder node.

### Rule 5 — Effective Authorization
Never report an action's auth requirement from a single attribute in isolation. Resolve class-level and action-level attributes together: `[AllowAnonymous]` on a class defeats `[Authorize]` on its actions (analyzer ASP0026), and `[Authorize(Roles = ...)]` on a class applies to every action that does not opt out. State the resulting effective requirement.

### Rule 6 — Secrets Never Appear
Report configuration keys by name only (`Jwt:SigningKey`, `ConnectionStrings:SqlServer`, `Seed:AdminPassword`). Never copy a value, even from a local `.env` or User Secrets store, into an output file. The same applies to `User.PasswordHash`, `User.PasswordSalt` and any token value.

---

## File Creation Validation Checklist

After generating each output file, verify every item before marking the step complete:

1. **File exists** — confirm the write succeeded at `audit/online-masa-rezervasyon.md` and `audit/online-masa-rezervasyon.html`
2. **Single document root** — `<!DOCTYPE html>` appears exactly once in the HTML file; `# OnlineMasaRezervasyonSistemi` heading appears exactly once in the MD file
3. **All 9 sections present** — Executive Summary, Tech Stack, Controller/Action Inventory, Service & Layer Catalogue, Data Layer, Auth & Wiring Model, External Dependencies, Risk Matrix, Handoff Notes
4. **No placeholder text** — no `{{PLACEHOLDER}}` strings remain in either output file
5. **No empty sections** — every section contains substantive content, not just a heading
6. **No empty tables** — every table has at least one data row
7. **Controller coverage** — the controller/action table contains at least one row per action method scanned in Step 2, across all controllers
8. **Minimum findings** — Risk Matrix contains at least 8 rows with `Confirmed` or `Inferred` tags
9. **Evidence cited** — every `Confirmed` finding cites a `file.cs:line`; every `Inferred` finding states its basis
10. **Ratings consistent** — all Impact and Remediation Effort values are exactly `High`, `Medium`, or `Low`
11. **Mermaid correctness** — all node names in the diagrams match real class names found in Steps 3 and 5; diagrams use `<pre class="mermaid">` in HTML
12. **Nav completeness** — every `<section id="…">` in the HTML has a matching `<a href="#…">` in `<nav>`
13. **Auth section is complete** — the Auth & Wiring Model section covers password verification, token issuance, cookie transport, silent refresh, rotation, reuse detection and token-version revocation, and the authorization map lists every controller
14. **Data layer cross-checked** — every entity's constraints were verified against `DataAccess/Migrations/`, not inferred from C# properties alone
15. **No secrets** — no configuration value, password hash, salt or token appears anywhere in either file

If any check fails, correct the file via targeted edits or full regeneration, then rerun all checklist items. The file is valid only when every check passes.

---

## Output Document Structure

### `online-masa-rezervasyon.md`

```markdown
# OnlineMasaRezervasyonSistemi — Application Audit

**Generated:** {{DATE}}

---

## 1. Executive Summary
[One-paragraph overview. State the overall risk posture and name the top 3 priority findings.]

---

## 2. Tech Stack
| Component | Version | Notes |
|---|---|---|
| .NET | {{version}} | {{source}} |
| Entity Framework Core | {{version}} | {{notes}} |
| … | … | … |

---

## 3. Controller/Action Inventory

### Controllers (`WebUI/Controllers`)
| Verb | Route | Handler | Auth | Anti-forgery | Bound Model | Returns |
|---|---|---|---|---|---|---|
| {{GET}} | {{/Controller/Action/{id?}}} | {{Class#Action}} | {{effective requirement}} | {{yes/n-a}} | {{DTO or —}} | {{View / RedirectToAction / Json}} |

> Routing is convention-based from Program.cs's single route (`{controller=Home}/{action=Index}/{id?}`) — no attribute routing exists. The Auth column states the effective requirement after resolving class- and action-level attributes together.

---

## 4. Service & Layer Catalogue
| Manager | Responsibility | Dal Interface(s) Injected | Consumed By | Ef*Dal Implementation |
|---|---|---|---|---|
| {{XManager}} | {{one sentence}} | {{IXDal}} | {{ControllerName(s)}} | {{EfXDal}} |

### Layer Dependency Direction
```
Core → Entity → DataAccess → Business → WebUI
```

### Request Chain (per feature)
```
controller (constructor-injected) → manager → *Dal interface → Ef*Dal → ReservationDbContext → entity
```

---

## 5. Data Layer

> Schema is Code First; `DataAccess/Migrations/` is the authoritative record.

### Entities & tables
| Entity | Table | Property | CLR Type | Constraint / Index / Seed |
|---|---|---|---|---|
| {{Table}} | {{Tables}} | {{Code}} | {{string}} | {{required, max 50, unique — file:line}} |

### Read DTOs (Entity/DTOs) & their source queries
| DTO | Fields | Produced By |
|---|---|---|
| {{TableDto}} | {{fields}} | {{EfTableDal.GetTableDtosAsync(), file:line}} |

### Reservation overlap model
[Explain the single-DateTime StartsAt/EndsAt design, half-open intervals, the query and the supporting index.]

---

## 6. Auth & Wiring Model

**[State the scheme plainly: JWT access + refresh in HttpOnly cookies, validated by JwtBearer.]**

### Sign-in flow
[AccountController.Login → AuthManager.LoginAsync → Pbkdf2PasswordHasher.Verify → JwtTokenHelper → AuthCookieManager, citing file:line.]

### Request validation path
[JwtRefreshMiddleware → UseAuthentication → OnMessageReceived → OnTokenValidated, citing file:line. Note the middleware ordering requirement.]

### Revocation model
[Refresh rotation, reuse detection, TokenVersion invalidation of unexpired access tokens.]

### Authorization map
| Controller | Requirement | Declared At |
|---|---|---|
| {{TablesController}} | {{Role: Admin}} | `{{file:line}}` |

### Dependency injection
[Confirm all registrations and the absence of `new` wiring, with 2-3 file:line examples.]

---

## 7. External Dependencies
| Purpose | Package | Version | Referenced By | Notes |
|---|---|---|---|---|
| ORM | Microsoft.EntityFrameworkCore | {{version}} | Core, DataAccess | {{notes}} |
| … | … | … | … | … |

> All versions are declared in `Directory.Packages.props`; a `Version` attribute on a `PackageReference` is a finding.

---

## 8. Risk Matrix

| # | Finding | Evidence (file:line) | Tag | Impact | Remediation Effort |
|---|---|---|---|---|---|
| 1 | {{Finding}} | `{{path:line}}` | Confirmed | High | High |
| … | … | … | … | … | … |

---

## 9. Handoff Notes
[None. | List out-of-scope findings and the target agent for each.]
```

---

## Finding Table Template

Minimum **8 rows** required. Use `High / Medium / Low` for all Impact and Remediation Effort values.

| # | Finding | Evidence (file:line) | Tag | Impact | Remediation Effort |
|---|---|---|---|---|---|
| 1 | {{Finding — concise noun phrase}} | `{{path/to/file.cs:line}}` | Confirmed | High | High |
| 2 | {{Finding — concise noun phrase}} | `{{path/to/file.cs:line}}` | Confirmed | Medium | Medium |
| 3 | {{Finding — concise noun phrase}} | `{{path/to/file.cs:line}}` | Inferred | Low | Low |
