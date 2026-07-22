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

- This is a single-solution ASP.NET Core MVC app, not a backend-with-companion-frontend split. Razor views plus the locally vendored assets under `WebUI/wwwroot/vendor` ARE the frontend. There is no Node build step and no separate frontend repo to hand off to.
- **The app has a full JWT authentication system.** SKILL.md's Project Context, Step 5 and the Auth & Wiring Model output section describe it together — if the scheme changes (for example moving to cookie authentication, or adding a real Web API surface with bearer headers), all three need updating in the same change so they cannot drift.
- **Everything is constructor-injected.** If a `new Manager(new EfDal())` ever reappears, that is a regression and Step 5 should report it as a finding, not describe it as the pattern.
- **`DataAccess/Migrations/` is the source of truth for the schema.** Step 4 must read it rather than inferring column types from C# properties alone. If the folder is ever removed or the project switches to a non-EF schema tool, Step 4 needs rewriting.
- **Validation is manual by design.** `FluentValidation.AspNetCore` was deliberately dropped, so there is no auto-validation pipeline. Step 7's "validation gaps" check exists precisely because of this and must not be removed as redundant.
- Three test projects exist under `tests/`. Step 6 audits coverage gaps — if a fourth project is added, or `DataAccess.Tests` switches away from the SQLite provider, update Step 6.
- **Baseline Versions must move with the codebase.** They currently sit at .NET 10 / EF Core 10.0.10 / FluentValidation 12.1.1, matching `Directory.Packages.props`. When the project upgrades, update the table — otherwise the skill will report the current state as a risk.
- Central Package Management is on. The "no `Version` attribute on `PackageReference`" check in Step 1 depends on it; drop that check only if CPM is disabled.
- Only the database is containerised (`docker-compose.yml`). There is no `Dockerfile` for the web app — Step 7 asserts this from the filesystem, so if one is added the operational-readiness finding changes.
