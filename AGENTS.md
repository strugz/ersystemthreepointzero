# ER System 3.0 Agent Guide

## Purpose of This File

This is the canonical instruction file for AI coding agents and developers working in this repository. Do not create a
second `Agent.MD` or another competing root-level agent guide. Keep this file current when the structure or
engineering rules change.

## What the Repository Holds

The repository holds one application, **ERFWeb** (ERS, Expense Report System), under `ERFWeb/`: an ASP.NET Core
(net10.0) API with EF Core on PostgreSQL and a Vue 3 + Vuetify SPA. `ERFWeb/README.md` is its reference
(configuration, database scripts, features, deployment and change log).

The legacy VB.NET WinForms desktop app (`ER System.sln`, installer, SQL Server scripts) and the `Web/` Manager and
Finance portal were removed on 2026-12-17. Their last state is the git tag `legacy-final`; check it out read-only when
an old rule or schema detail is needed. Do not restore them into the working tree.

## Repository Map

| Path | Responsibility |
| --- | --- |
| `ERFWeb/Backend/ERFWeb.sln` | Backend solution |
| `ERFWeb/Backend/src/ERFWeb.Api/` | HTTP boundary and composition: controllers, auth, antiforgery, policies, middleware, background jobs |
| `ERFWeb/Backend/src/ERFWeb.Application/` | DTOs, use-case contracts, validation, orchestration interfaces |
| `ERFWeb/Backend/src/ERFWeb.Domain/` | Pure rules and values (workflow, Finance rules, R47 layout); no project dependencies |
| `ERFWeb/Backend/src/ERFWeb.Infrastructure/` | EF Core, PostgreSQL, gateways (SMS, email, CRM, FWMS, MDMPI.App), PDF rendering |
| `ERFWeb/Backend/tests/ERFWeb.Tests/` | Domain rule tests and architecture guardrail tests (no database) |
| `ERFWeb/Backend/tools/` | Publish, deploy, backup and health-check scripts |
| `ERFWeb/Frontend/erfweb-client/` | Vue 3 SPA (`app`, `views`, `layouts`, `features`, `shared`) |
| `ERFWeb/Database/` | Numbered forward scripts `NNN_*.sql`, `maintenance/` and `mdmpi_app/` scripts, all applied by hand |
| `ERFWeb/Document/` | Plan, role guides, help-video kits and videos |

Generated folders (`bin/`, `obj/`, `node_modules/`, `dist/`, `releases/`, `graphify-out/`) are not source.

Backend dependency direction:

```text
ERFWeb.Api -> ERFWeb.Application, ERFWeb.Infrastructure
ERFWeb.Infrastructure -> ERFWeb.Application -> ERFWeb.Domain
ERFWeb.Domain -> nothing
```

Frontend dependency direction: `app -> views/layouts -> features -> shared`. `shared` imports nothing from features,
views, layouts or app; features do not import other features; route views coordinate them.

## Where New Files Belong

| New responsibility | Location |
| --- | --- |
| Route, controller, policy, middleware, hosted job | `ERFWeb.Api` |
| DTO, contract, validation, orchestration interface | `ERFWeb.Application/Features/<feature>` |
| Pure rule, status or value type | `ERFWeb.Domain/<area>` |
| EF Core mapping, service implementation, external gateway | `ERFWeb.Infrastructure/<area>` |
| Backend test | `ERFWeb.Tests`, mirroring the production area |
| Schema change | A new numbered script in `ERFWeb/Database/` |
| Feature component, typed API module, feature type | `erfweb-client/src/features/<feature>/` |
| Route view, layout, app setup, reusable UI | `views/`, `layouts/`, `app/`, `shared/` |

## Rules

- Make small, buildable changes; keep them to the requested task. Do not revert or clean up unrelated user changes.
- Keep controllers thin and Vue components free of business rules; no business logic in either.
- Use request and response DTOs; never expose EF entities or trust client-supplied user IDs for authorization.
- Routes under `/api`, async with `CancellationToken`, errors as RFC 7807 `ProblemDetails`, `409 Conflict` for stale
  or out-of-order workflow actions. Authorization is enforced in the API; frontend checks are presentation only.
- Protect cookie-authenticated mutations with antiforgery.
- EF Core + LINQ only on PostgreSQL (snake_case, no stored procedures). Never run `dotnet ef database update`
  against `erms_db`; schema changes are new numbered, idempotent scripts with a commented rollback, applied by hand.
- Use Vue 3 Composition API with `<script setup lang="ts">`, typed props and events, and the existing shared API
  client, dialogs, formatters and design tokens before adding new ones.
- No empty catches. Never log or return secrets, connection strings, cookies, tokens, phone numbers, emails,
  receipt contents or personal data.
- Comments explain why (business rules, non-obvious constraints), not what the code does.

## Code Design (SOLID)

Apply SOLID to new code and to code a task already touches. Do not refactor existing code toward it unless asked; the
Rules above and "Do Not Do" below come first. Add an abstraction only when a second implementation, a test or a real
boundary needs it, never "just in case".

- **S, one class, one job.** A controller binds, authorizes and returns; an Application service orchestrates; a pure
  rule lives in a static Domain class with no I/O (follow `ApprovalWorkflow`, `FinanceRules`, `FilingCutoffRules`,
  `AllowanceCalculator`); EF Core and gateways stay in Infrastructure. Frontend: route views coordinate, feature
  components show, HTTP calls go in the feature's typed `api.ts`, reusable logic in a composable under
  `shared/composables` or the feature.
- **O, extend, don't edit.** Add a case as a new rule entry, enum value or rule class, not another `if` chain in a
  service or component: follow `ApprovalRouting` / `ApprovalSequence`, `FinanceRuleSet`, `FareModeRule` and the
  admin-edited rates and settings. Change a Domain rule in one place and cover it with a Domain test.
- **L, subtypes stay safe.** An implementation keeps its interface's contract: same inputs, results, errors and
  `409`/`ProblemDetails` behaviour. A test fake behaves like the real gateway's contract. No
  `NotImplementedException` or silent no-op in an implementation.
- **I, small interfaces.** Shape an interface around one caller's need, as the existing ones are (`ISmsGateway`,
  `IEmailGateway`, `IClock`, `ICurrentUser`, `IReportAccessPolicy`, `IApprovalNotifier`), not one large service per
  table. No generic repositories (see "Do Not Do").
- **D, depend on abstractions.** Application declares the interface, Infrastructure implements it and registers it in
  `DependencyInjection.cs`; inject through constructors. Use `IClock` for time and `ICurrentUser` for the caller,
  never `DateTime.Now` or a client-sent user ID in business code. `Architecture/DependencyTests.cs` guards the
  direction; keep it passing.
- **Not a fit:** numbered SQL scripts, DTOs, Domain enums and records, and tools scripts. Do not add an interface with
  one implementation and no test that needs it.

## Build and Verification

From `ERFWeb/Backend`: `dotnet build ERFWeb.sln`, `dotnet test ERFWeb.sln`,
`dotnet format ERFWeb.sln --verify-no-changes` (warnings are errors).
From `ERFWeb/Frontend/erfweb-client`: `npm ci`, `npm run lint`, `npm run build` (no frontend unit tests).

If a check cannot run here, say so rather than claiming success. Docs-only changes need no build.

## Do Not Do

- Do not rewrite or restructure broadly, or add generic repositories, base controllers or MediatR without an explicit
  requirement.
- Do not reverse the dependency directions above.
- Do not auto-apply database changes or edit applied numbered scripts.
- Do not commit secrets, `appsettings.json`, machine-specific configuration or build output.
