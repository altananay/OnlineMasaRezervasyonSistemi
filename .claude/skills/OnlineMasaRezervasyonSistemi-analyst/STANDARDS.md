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
    <a href="#auth">Auth & Wiring</a>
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
          <tr><td>.NET</td><td>{{version}}</td><td>{{notes — flag EOL if below baseline}}</td></tr>
          <tr><td>ASP.NET Core MVC</td><td>{{version}}</td><td>{{notes — Razor views, AddControllersWithViews only}}</td></tr>
          <tr><td>Entity Framework Core</td><td>{{version}}</td><td>{{notes}}</td></tr>
          <tr><td>EF Core SQL Server provider</td><td>{{version}}</td><td>{{notes}}</td></tr>
          <tr><td>FluentValidation</td><td>{{version}}</td><td>{{notes}}</td></tr>
          <tr><td>FluentValidation.AspNetCore</td><td>{{version}}</td><td>{{notes}}</td></tr>
          <tr><td>Scaffolding tool (dev-only)</td><td>{{version}}</td><td>Microsoft.VisualStudio.Web.CodeGeneration.Design, WebUI.csproj only</td></tr>
        </tbody>
      </table>
    </section>

    <section id="controllers">
      <h2>3. Controller/Action Inventory</h2>
      <h3>Controllers (<code>WebUI/Controllers</code>)</h3>
      <table>
        <thead><tr><th>Verb</th><th>Route</th><th>Handler</th><th>Auth</th><th>Bound Model</th><th>Returns</th></tr></thead>
        <tbody>
          <tr>
            <td>{{GET/POST}}</td>
            <td><code>{{/Controller/Action/{id?}}}</code></td>
            <td>{{ClassName#Action}}</td>
            <td><span class="badge none">None</span></td>
            <td>{{Entity/DTO type or —}}</td>
            <td>{{View / RedirectToAction / Json}}</td>
          </tr>
        </tbody>
      </table>
      <p><em>Routing is entirely convention-based via the single route registered in Program.cs (<code>{controller=Home}/{action=Index}/{id?}</code>) — there is no attribute routing anywhere in this codebase. Auth is "None" for every row unless SKILL.md's audit procedure finds an <code>[Authorize]</code> attribute somewhere — do not guess.</em></p>
    </section>

    <section id="services">
      <h2>4. Service &amp; Layer Catalogue</h2>
      <table>
        <thead><tr><th>Manager</th><th>Responsibility</th><th>Dal Interface Used</th><th>Instantiated By (controllers)</th><th>Ef*Dal Implementation</th></tr></thead>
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
  C1["{{ControllerName}} (new Manager(new EfDal()))"]
  S1[{{ManagerName}}]
  P1[{{IXDal interface}}]
  A1[{{EfXDal}}]
  D1[OnlineMasaRezervasyonContext]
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
      <p><em>No Flyway/EF Core migrations exist in this repo — the SQL Server schema is not visible in source control. Everything below is reverse-engineered from <code>Entity/Concrete</code> classes and <code>OnlineMasaRezervasyonContext.OnModelCreating</code> only.</em></p>
      <details open>
        <summary>Entities & DbSets</summary>
        <table>
          <thead><tr><th>Entity</th><th>DbSet</th><th>Property</th><th>CLR Type</th><th>OnModelCreating Override</th></tr></thead>
          <tbody>
            <tr><td>{{Masa}}</td><td>{{Masalar}}</td><td>{{MasaId}}</td><td>{{int}}</td><td>{{none / column remap, cite line}}</td></tr>
          </tbody>
        </table>
      </details>
      <details>
        <summary>Read DTOs (Entity/DTOs) &amp; their source queries</summary>
        <table>
          <thead><tr><th>DTO</th><th>Fields</th><th>Produced By</th></tr></thead>
          <tbody>
            <tr><td>{{MasaDTO}}</td><td>{{fields}}</td><td>{{EfMasaDal.GetMasaDto(), file:line}}</td></tr>
          </tbody>
        </table>
      </details>
    </section>

    <section id="auth">
      <h2>6. Auth &amp; Wiring Model</h2>
      <p><strong>{{State plainly: no authentication or authorization exists in this codebase.}}</strong></p>
      <h3>"Login" Flow (email lookup only, no credential check)</h3>
      <pre class="mermaid">
sequenceDiagram
  participant Client
  participant HomeController
  participant LoginValidator
  participant KullaniciManager
  Client->>HomeController: GET /Home/Login?Eposta=...
  HomeController->>LoginValidator: Validate(email format + @fmc-ag.com domain)
  LoginValidator-->>HomeController: valid / invalid
  HomeController->>KullaniciManager: GetByEmail(eposta)
  KullaniciManager-->>HomeController: Kullanici or null
  HomeController-->>Client: Redirect to Profile/Index (found) or Kullanici/KullaniciEkle (not found)
      </pre>
      <h3>Controller Wiring Pattern</h3>
      <p>{{Describe the manual `new Manager(new EfDal())` field-initializer pattern used by every controller, cite 2-3 examples with file:line, and confirm Program.cs registers zero DI services for Business/DataAccess types.}}</p>
    </section>

    <section id="dependencies">
      <h2>7. External Dependencies</h2>
      <table>
        <thead><tr><th>Dependency</th><th>Package</th><th>Version</th><th>Declared In</th><th>Notes</th></tr></thead>
        <tbody>
          <tr><td>ORM</td><td>Microsoft.EntityFrameworkCore</td><td>6.0.7</td><td>Core/Entity/DataAccess/Business .csproj</td><td>{{notes}}</td></tr>
          <tr><td>ORM (SQL Server)</td><td>Microsoft.EntityFrameworkCore.SqlServer</td><td>6.0.7</td><td>same as above</td><td>{{notes}}</td></tr>
          <tr><td>Validation</td><td>FluentValidation</td><td>11.1.0</td><td>Business.csproj, WebUI.csproj</td><td>{{notes}}</td></tr>
          <tr><td>Validation (MVC integration)</td><td>FluentValidation.AspNetCore</td><td>11.1.2</td><td>Business.csproj, WebUI.csproj</td><td>{{version mismatch with FluentValidation core — flag}}</td></tr>
          <tr><td>Scaffolding (dev-only)</td><td>Microsoft.VisualStudio.Web.CodeGeneration.Design</td><td>6.0.8</td><td>WebUI.csproj</td><td>{{notes}}</td></tr>
        </tbody>
      </table>
      <p><em>Confirm this list against the 5 .csproj files directly — report any dependency found beyond it rather than assuming the list above is exhaustive for future changes.</em></p>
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
- Auth badges must use the `none` class (this app has no authentication — don't invent `public`/`protected` distinctions that don't exist).
- `lang` attribute on `<html>` is required.

---

## Syntax Rules

### Rule 1 — Route Accuracy
There is no attribute routing in this codebase. Always derive the route from the single convention route in `Program.cs` (`{controller=Home}/{action=Index}/{id?}`) combined with the controller's class name (minus the `Controller` suffix) and the action method name. Example: `MasaController.MasaEkle()` → route is `/Masa/MasaEkle`. Never invent a `[Route]`-style path that isn't backed by an actual attribute.

### Rule 2 — Model/DTO Names
Use the simple class name only (no namespace prefix) in tables. If the action takes no bound parameter, write `—`. If the action binds a primitive (`int id`, `string Eposta`), name the parameter directly rather than writing a type name.

### Rule 3 — Evidence Citations
All `Confirmed` findings must cite `ClassName.cs:lineNumber`. All `Inferred` findings must state the basis, e.g. `Inferred from the absence of an [Authorize] attribute across all files in WebUI/Controllers`. Never cite a file you have not read.

### Rule 4 — Mermaid Diagram Node Names
Use the actual C# class simple name (no namespace). Do not invent node names that don't exist in the codebase. If a manager has no further dependency, omit the arrow rather than adding a placeholder node.

---

## File Creation Validation Checklist

After generating each output file, verify every item before marking the step complete:

1. **File exists** — confirm the write succeeded at `audit/online-masa-rezervasyon.md` and `audit/online-masa-rezervasyon.html`
2. **Single document root** — `<!DOCTYPE html>` appears exactly once in the HTML file; `# OnlineMasaRezervasyonSistemi` heading appears exactly once in the MD file
3. **All 9 sections present** — Executive Summary, Tech Stack, Controller/Action Inventory, Service & Layer Catalogue, Data Layer, Auth & Wiring Model, External Dependencies, Risk Matrix, Handoff Notes
4. **No placeholder text** — no `{{PLACEHOLDER}}` strings remain in either output file
5. **No empty sections** — every section contains substantive content, not just a heading
6. **No empty tables** — every table has at least one data row
7. **Controller coverage** — the controller/action table contains at least one row per action method scanned in Step 2, across all 10 controllers
8. **Minimum findings** — Risk Matrix contains at least 8 rows with `Confirmed` or `Inferred` tags
9. **Evidence cited** — every `Confirmed` finding cites a `file.cs:line`; every `Inferred` finding states its basis
10. **Ratings consistent** — all Impact and Remediation Effort values are exactly `High`, `Medium`, or `Low`
11. **Mermaid correctness** — all node names in the dependency graphs match real class names found in Step 3; diagrams use `<pre class="mermaid">` in HTML
12. **Nav completeness** — every `<section id="…">` in the HTML has a matching `<a href="#…">` in `<nav>`
13. **Auth section is honest** — the Auth & Wiring Model section explicitly states there is no authentication, rather than presenting a role/permission model that doesn't exist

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
| .NET | {{version}} | {{at/below baseline}} |
| ASP.NET Core MVC | {{version}} | {{notes}} |
| Entity Framework Core | {{version}} | {{notes}} |
| … | … | … |

---

## 3. Controller/Action Inventory

### Controllers (`WebUI/Controllers`)
| Verb | Route | Handler | Auth | Bound Model | Returns |
|---|---|---|---|---|---|
| {{GET}} | {{/Controller/Action/{id?}}} | {{Class#Action}} | None | {{Entity/DTO or —}} | {{View / RedirectToAction / Json}} |

> Routing is convention-based from Program.cs's single route (`{controller=Home}/{action=Index}/{id?}`) — no attribute routing exists. Auth is "None" for every action; this app has no authentication.

---

## 4. Service & Layer Catalogue
| Manager | Responsibility | Dal Interface Used | Instantiated By | Ef*Dal Implementation |
|---|---|---|---|---|
| {{XManager}} | {{one sentence}} | {{IXDal}} | {{ControllerName(s)}} | {{EfXDal}} |

### Layer Dependency Direction
```
Core → Entity → DataAccess → Business → WebUI
```

### Request Chain (per feature)
```
controller (new Manager(new EfDal())) → manager → *Dal interface → Ef*Dal → OnlineMasaRezervasyonContext → entity
```

---

## 5. Data Layer

> No Flyway/EF Core migrations exist in this repo — everything below is reverse-engineered from `Entity/Concrete` and `OnlineMasaRezervasyonContext.OnModelCreating` only.

### Entities & DbSets
| Entity | DbSet | Property | CLR Type | OnModelCreating Override |
|---|---|---|---|---|
| {{Masa}} | {{Masalar}} | {{MasaId}} | {{int}} | {{none / remap, cite line}} |

### Read DTOs (Entity/DTOs) & their source queries
| DTO | Fields | Produced By |
|---|---|---|
| {{MasaDTO}} | {{fields}} | {{EfMasaDal.GetMasaDto(), file:line}} |

---

## 6. Auth & Wiring Model

**[State plainly: no authentication or authorization exists in this codebase.]**

### "Login" Flow (email lookup only, no credential check)
[Describe HomeController.Login → LoginValidator → KullaniciManager.GetByEmail, citing file:line. Make clear no password is checked.]

### Controller Wiring Pattern
[Describe the manual `new Manager(new EfDal())` pattern with 2-3 file:line examples, and confirm Program.cs has zero Business/DataAccess DI registrations.]

---

## 7. External Dependencies
| Dependency | Package | Version | Declared In | Notes |
|---|---|---|---|---|
| ORM | Microsoft.EntityFrameworkCore | 6.0.7 | Core/Entity/DataAccess/Business .csproj | {{notes}} |
| Validation | FluentValidation | 11.1.0 | Business.csproj, WebUI.csproj | {{notes}} |
| … | … | … | … | … |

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
