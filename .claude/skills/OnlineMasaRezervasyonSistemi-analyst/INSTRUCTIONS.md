# OnlineMasaRezervasyonSistemi — Skill Notes

> Supporting reference for [SKILL.md](SKILL.md). Not required reading to run the skill — this is for maintaining/extending the skill itself.

## How this skill is invoked

This is a standard Claude Code project skill living at `.claude/skills/OnlineMasaRezervasyonSistemi-analyst/`. Claude Code handles discovery and invocation natively — there is no separate orchestration layer to maintain:

- **Automatic**: Claude loads it when a prompt matches `SKILL.md`'s `description`/`when_to_use` (e.g. "audit the app", "map the controllers").
- **Manual**: type `/OnlineMasaRezervasyonSistemi-analyst` (the command name comes from the directory name, not the frontmatter `name` field).
- Only `SKILL.md` loads automatically on invocation. `STANDARDS.md` (and this file) are supporting files Claude reads on demand, when `SKILL.md` points to them — this keeps the always-in-context cost to just the `description` line until the skill actually runs.

## File layout

| File | Purpose |
|---|---|
| `SKILL.md` | Entry point — role, project context, constraints, and the step-by-step procedure. Required. |
| `STANDARDS.md` | Output templates (HTML/MD scaffolds), syntax rules, and the File Creation Validation Checklist. Loaded when generating/validating output. |
| `INSTRUCTIONS.md` (this file) | Maintenance notes only — not part of the audit procedure. |

## Adding another skill to this project

Create `.claude/skills/<new-skill-name>/SKILL.md` with `name`/`description` frontmatter (description drives auto-invocation — put the trigger phrase first). Add supporting files in the same directory and reference them from `SKILL.md` with a relative markdown link, e.g. `[REFERENCE.md](REFERENCE.md)`. Keep `SKILL.md` itself under ~500 lines; move long reference material to supporting files. No shared registry file is needed — each skill directory is self-contained and Claude Code discovers it automatically.

## Repo-specific caveats to keep in sync with SKILL.md

- This is a single-solution ASP.NET Core MVC app, not a backend-with-companion-frontend split — Razor views + the vendored static theme under `WebUI/wwwroot/tema` ARE the frontend. There is no separate frontend repo/skill to hand off to.
- The whole app has **no authentication system**. If a login/password/session feature is ever added, `SKILL.md`'s Project Context, Step 5, and the Auth & Wiring Model output section all need updating together — don't let them drift (one describing "no auth" while the code has grown one).
- Controllers currently `new` up their own `Business/Concrete` managers and `DataAccess/Concrete/EntityFramework` DALs — there is no ASP.NET Core DI registration for these types in `Program.cs`. If this ever changes (constructor injection + `builder.Services.AddScoped<...>()`), update SKILL.md Step 3/Step 5 and STANDARDS.md's dependency-graph guidance accordingly.
- There is no Flyway/EF Core migrations history in this repo — the SQL Server schema lives outside the codebase. If a `Migrations/` folder is ever added, Step 4 needs to start reading it as the source of truth for column types/constraints instead of inferring only from C# entity properties and `OnModelCreating`.
- If a test project (`*.Tests.csproj`) is ever added to `OnlineMasaRezervasyon.sln`, update the "Test coverage" bullet in SKILL.md Step 6 — it currently asserts zero test coverage as a Confirmed finding.
