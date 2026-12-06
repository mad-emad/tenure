# 11 Work packages

This chapter is the parallel build plan. It splits the build into work packages that different implementers can carry out at the same time without editing the same files. For each package it gives the scope, the chapters to read, the paths it owns, what it depends on, and when it is done. It then fixes the rules for shared files, the order in which finished packages are merged, how the generated contract files are handled when two packages change the API, and a dependency diagram. D51 approved sixteen packages; WP-00 and WP-22 were split out of the integrator's work afterwards, giving eighteen.

Read this chapter before starting any package, together with the specification's entry document [`README.md`](README.md), [`05-architecture.md`](05-architecture.md) (structure and conventions), [`06-tooling.md`](06-tooling.md) (commands and checks) and [`07-testing.md`](07-testing.md) (what each package must test). Who carries out which package is decided separately; this chapter assigns no people.

Requirement prefix: `WP`. Package names use the same prefix with a two-digit number (`WP-04`); requirements use three digits (`WP-101`) so the two never look alike.

## 1. How to read a package

**Path shorthands.** `api/` means `apps/api/src/Tenure.Api/`. `tests/` means `apps/api/tests/Tenure.Api.Tests/`. `web/` means `apps/web/src/`. Any other path starts at the repository root.

**Owns** lists the paths the package may create, change or delete while it is open. No two packages that are open at the same time own the same path (§7 checks this). **Reads** lists what the package needs but must not change; anything not owned may always be read. **Hands over** lists paths whose ownership moves to another package or to the integrator when this package lands (the complete list is in §7.2).

**The integrator** is the role defined in `05-architecture.md` §9: it merges finished packages one at a time and owns the shared files after the foundation. It is not a package.

**Landed** means: the integrator has merged the package into the main branch and `pnpm verify` passes on the main branch after the merge.

| ID | Requirement |
|---|---|
| WP-101 | A package edits only the paths it owns. A change it needs elsewhere (a shared component, a new dependency, a change to `Common/`, a new route, an entity's mapped shape, a new error code for the catalogue of `05-architecture.md` §3.5) is written as a request to the integrator in the package's report, with one line on why. |
| WP-102 | A package works on its own branch, starting from the main branch as it stood when the package's dependencies had landed. Before it reports done, it rebases on the current main branch, regenerates the contract (`pnpm gen:api`), and runs `pnpm verify`. |
| WP-103 | A package's report lists: what was built, the commands run and their results, the requests to the integrator, and anything left open. A package is not done while its report says a check fails. |

## 2. Overview

| Stage | Packages | Runs | Opens when |
|---|---|---|---|
| Foundation | WP-00 Repository foundation | alone | the start |
| | WP-01 API platform and WP-02 Web platform | side by side | WP-00 has landed |
| | WP-03 Schema | alone on the API side, beside WP-02 | WP-01 has landed |
| | WP-04 Reference slice (Departments) | alone | WP-02 and WP-03 have landed |
| Parallel modules | WP-10 to WP-18 | side by side | WP-04 has landed (the gate) |
| Alongside | WP-19 Self-hosting and public docs | beside everything | WP-00 has landed |
| | WP-21 Demo | beside the modules | WP-03 has landed for its API paths and WP-02 for its web paths (it finishes after the modules) |
| After the modules | WP-20 Dashboard, home and My team | beside the end of WP-21 | WP-10 to WP-18 have landed |
| Final | WP-22 Hardening and integration | alone | every other package has landed |

```mermaid
flowchart LR
  WP00[WP-00 Repository foundation] --> WP01[WP-01 API platform]
  WP00 --> WP02[WP-02 Web platform]
  WP00 --> WP19[WP-19 Self-hosting and docs]
  WP01 --> WP03[WP-03 Schema]
  WP02 --> WP04[WP-04 Reference slice]
  WP03 --> WP04
  WP03 --> WP21[WP-21 Demo]
  WP04 --> WP10[WP-10 Organization]
  WP04 --> WP11[WP-11 People]
  WP04 --> WP12[WP-12 Attendance]
  WP04 --> WP13[WP-13 Leave]
  WP04 --> WP14[WP-14 Compensation]
  WP04 --> WP15[WP-15 Expenses]
  WP04 --> WP16[WP-16 Assets and Documents]
  WP04 --> WP17[WP-17 Hiring and Exits]
  WP04 --> WP18[WP-18 Engagement]
  WP12 -. IWorkCalendar, faked until landed .-> WP13
  WP11 -. IEmployeeDirectory, faked until landed .-> WP17
  WP10 --> WP20[WP-20 Dashboard, home, My team]
  WP11 --> WP20
  WP12 --> WP20
  WP13 --> WP20
  WP14 --> WP20
  WP15 --> WP20
  WP16 --> WP20
  WP17 --> WP20
  WP18 --> WP20
  WP10 --> WP21
  WP11 --> WP21
  WP12 --> WP21
  WP13 --> WP21
  WP14 --> WP21
  WP15 --> WP21
  WP16 --> WP21
  WP17 --> WP21
  WP18 --> WP21
  WP20 --> WP22[WP-22 Hardening and integration]
  WP21 --> WP22
  WP19 --> WP22
```

Solid arrows are "must have landed before the next one can finish". Dotted arrows are interface dependencies that do not block: the consumer builds and tests against a fake of the interface declared in `Common/Contracts/` and switches to the real one when its owner lands.

## 3. Foundation packages

The foundation is serial where it must be and parallel where paths allow. Its last package, WP-04, is **the gate**: no module package starts before it has landed, because every module copies it.

### WP-00 Repository foundation

| | |
|---|---|
| **Scope** | Every root file of `05-architecture.md` §2.1 except those WP-19 owns; the tooling of `06-tooling.md` (formatter, linters, analyzers, banned symbols, hooks, commit-message check, secret scan, root scripts `dev`, `check`, `verify`, `gen:api`, `test:*`); `LICENSE`, `CONTRIBUTING.md`, `.csharpierrc.json` and `.vscode/` (recommended extensions and settings); the three `AGENTS.md` files and the three `CLAUDE.md` files (at the root and in each app) with the text of `06-tooling.md`; `compose.dev.yaml` with postgres, the test database on port 5433 and a mail catcher; the .NET solution, the API project and the test project; an API that boots with `/health/live` and `/health/ready`; a minimal endpoint discovery and OpenAPI pipeline that writes `contracts/openapi.json` for one real endpoint, `GET /api/v1/instance`; Orval generating the client for it (`05-architecture.md` §5.6, open point 1); a web app that boots and renders one page; the forwarding route handler of WEB-15, with its three proofs run against the Next.js standalone server output; the toolchain smoke checks of `06-tooling.md`; the time of each hook and of `pnpm verify` measured and written to `docs/development.md`. |
| **Read** | `README.md`, `05-architecture.md` (§2, §3.1, §3.14, §5, §6.3), `06-tooling.md` (all), `07-testing.md` (runner and database for tests), `08-self-hosting.md` (variables the development set-up needs). |
| **Owns** | `AGENTS.md`, `CLAUDE.md`, `CONTRIBUTING.md`, `LICENSE`, `.csharpierrc.json`, `.vscode/**`, `.editorconfig`, `.gitattributes`, `.gitignore`, `.gitleaks.toml`, `.node-version`, `global.json`, `Tenure.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `BannedSymbols.txt`, `.config/**`, `package.json`, `pnpm-workspace.yaml`, `pnpm-lock.yaml`, `lefthook.yml`, `commitlint.config.mjs`, `.oxfmtrc.json`, `compose.dev.yaml`, `scripts/**`, `docs/development.md`, `apps/api/AGENTS.md`, `apps/api/CLAUDE.md`, `api/Tenure.Api.csproj`, `api/Program.cs`, `api/appsettings.json`, `api/appsettings.Development.json`, `api/Common/**` (minimal), `api/Features/Setup/GetInstance.cs` (the instance endpoint; nothing else of `Features/Setup/`), `tests/Tenure.Api.Tests.csproj`, `apps/web/AGENTS.md`, `apps/web/CLAUDE.md`, `apps/web/package.json`, `apps/web/next.config.ts`, `apps/web/tsconfig.json`, `apps/web/.oxlintrc.json`, `apps/web/orval.config.ts`, `apps/web/vitest.config.ts`, `apps/web/playwright.config.ts`, `apps/web/knip.json`, `apps/web/postcss.config.mjs`, `apps/web/tools/**`, `apps/web/public/**`, `web/**` (minimal boot files). |
| **Hands over** | `api/Common/**` and `api/Features/Setup/GetInstance.cs` to WP-01, which owns the rest of `Features/Setup/` from its start and may add fields to `GetInstance.cs`; `web/**` to WP-02; every other owned path to the integrator. |
| **Depends on** | nothing |
| **Landed when** | `pnpm install` with the frozen lockfile succeeds on a clean clone; `pnpm check` and `pnpm verify` pass on the near-empty tree; `pnpm gen:api` writes `contracts/openapi.json` and the generated client for `GET /api/v1/instance`, and running it twice produces no diff; the drift check fails when the endpoint's response record is changed without regenerating, and passes again after regenerating; each hook runs and blocks what `06-tooling.md` says it blocks; the three WEB-15 proofs (cookies, the largest multipart upload, a `ProblemDetails` body) pass through the forwarding route handler and are recorded in `docs/development.md`; the confirmed `orval.config.ts` and a sample of its output are recorded there too. |

### WP-01 API platform

| | |
|---|---|
| **Scope** | Everything in `api/Common/` (`05-architecture.md` §3.2): session and Identity set-up, session validation (it fills `TenantContext` and ends an expired demo's sessions, `04-security.md` SEC-10), `CurrentUser`, `Policies`, `Access` and `AccessErrors`, the same-origin check, tenancy (§3.6, including `RequireAsync` and `RequireReferenceAsync`), `AppDbContext` and `ModelConventions` (including the status concurrency token of API-30), the audit and tenant interceptors, `RowLocks`, paging, sorting and search helpers, errors, `CommonErrors` and the exception handler (§3.5), the console-command dispatcher and the `migrate` command (API-02), endpoint discovery, OpenAPI conventions (§5.5, including schema names, required members, enum strings, `x-tenure-policy` and the reference behind its flag), every interface of `05-architecture.md` §3.4 with its signature (`IProvisioningStep` included), `Notifier`, `ActivityLog`, `OrgClock`, the daily-task host, `Common/Files/` (the file store, the upload helper and the download endpoint `GET /api/v1/files/{id}`), the email sender and its queue, the CSV and Excel writers, rate limiting, configuration options, health. The Identity module (session endpoints, sign-in, sign-out, the password-reset request and completion, the invitation preview and acceptance, its daily token clean-up (`04-security.md` SEC-25), change own password, the `reset-link` command) and the Setup module (the instance endpoint taken over from WP-00, the setup code check, first-run setup, `IOrganizationFactory` with its `Minimal` and `Demo` profiles and its provisioning steps). The entities those need (organization, first company, the core of the employee record, the user, tokens, stored files, data-protection keys), written to `03-data-model.md`, and a first `Initial` migration for them. The test host `ApiFactory`, the `TestOrganization` builder and `AuthedClient` (`07-testing.md`), and the architecture tests of `04-security.md` and `05-architecture.md` (model, endpoint policy, source allow-lists, module boundaries API-07, error codes API-16, operation ids API-68, validation keys API-20). |
| **Read** | `05-architecture.md` (§3, §5), `04-security.md` (all), `03-data-model.md` (conventions and the entities named above), `08-self-hosting.md` (configuration, first-run setup, files, email, health), `09-demo.md` (expiry and demo sessions, for the expiry check and the factory's demo option), `07-testing.md`. |
| **Owns** | `api/Common/**`, `api/Features/Identity/**`, `api/Features/Setup/**`, `api/Features/Organization/Domain/**`, `api/Features/People/Domain/**`, `tests/Support/**`, `tests/Architecture/**`, `tests/Features/Identity/**`, `tests/Features/Setup/**`, `tests/Features/*/AccessMatrix.cs` and `tests/Features/*/SweepMap.cs` (empty stubs, handed over per §7.2). |
| **Hands over** | `api/Features/*/Domain/**` and `api/Common/Persistence/Migrations/**` to WP-03; everything else to the integrator. |
| **Depends on** | WP-00 |
| **Landed when** | an integration test signs in a person of an organization made by `TestOrganization` and reads `GET /api/v1/session` with the right capabilities; first-run setup creates an organization through `IOrganizationFactory` (the default shift is added once WP-12's provisioning step lands) and then answers 404; a stored file is downloaded through `GET /api/v1/files/{id}` and is not found from another organization; `reset-link` prints a working link; the model, endpoint-policy, source and boundary tests pass; a deliberately broken endpoint (no policy, an `organizationId` parameter, an `IgnoreQueryFilters` call outside the allow-list) makes the matching test fail; a `DomainException`, a validation failure, an unknown body id, a unique violation, a concurrent decision and an unhandled exception each produce the ProblemDetails and catalogue code of `05-architecture.md` §3.5; the daily-task host runs a test task once per organization and local date; `contracts/openapi.json` shows the naming, required, enum and policy conventions. |

### WP-02 Web platform and design system

| | |
|---|---|
| **Scope** | The design tokens in `globals.css`, the primitives, the shared components and the shell of `10-interface.md`; `lib/` (`fetcher.ts`, `problem.ts` with `ApiError`, `applyProblemDetails` and `problemMessage`, `query-client.ts`, `session/`, `env.ts`, `routes.ts` complete from the route table, `format.ts`, `utils.ts`); `proxy.ts`; the root layout with its providers, the `(marketing)`, `(auth)` and `(app)` groups, the `team/`, `admin/` and `admin/compensation/` guard layouts, error, loading and not-found files (`05-architecture.md` §6.1, §6.9); the sign-in, forgot-password, reset-password, activate and setup pages and `/settings`; the component gallery `web/app/(dev)/components/page.tsx` (`10-interface.md`); a placeholder `page.tsx` for every other route of `05-architecture.md` §6.2 (WEB-37); the stubs of the shell slots (WEB-33); `useTableState`; the tests of the route registry, `applyProblemDetails`, `useTableState` and the components with logic. It works against the contract of WP-00 until WP-01 lands; its sign-in pages are finished after WP-01 has landed. |
| **Read** | `10-interface.md` (all), `05-architecture.md` (§6, §7), `01-product.md` (navigation), `04-security.md` (session cookie, sign-in, reset and invitation flows), `08-self-hosting.md` (first-run setup page), `07-testing.md` (web tests). |
| **Owns** | `web/**` except `web/lib/api/generated/**`, which belongs to no package. |
| **Hands over** | each route folder of `05-architecture.md` §6.2 to the package named in its "Package" column; `web/features/notifications/components/notification-bell.tsx` to WP-18; `web/features/demo/components/demo-bar.tsx` to WP-21; `web/features/people/components/command-search.tsx` to WP-11; `web/app/(marketing)/**` to WP-21; everything else to the integrator. |
| **Depends on** | WP-00; WP-01 for the sign-in pages to work end to end |
| **Landed when** | every shared component of `10-interface.md` exists and the ones with logic are tested; the shell renders in light and dark at 360, 768 and 1280 pixels; a person can sign in, land on their home, see the navigation their capabilities allow, open each placeholder, be refused an area they may not use with "page not found", and sign out; the route-registry test passes; reset and invitation links, read from the URL fragment, work with the copy-link flow, and in a demo organization the activate and reset pages show that passwords are not set in the demo. |

### WP-03 Schema

| | |
|---|---|
| **Scope** | Every entity, enum and configuration of `03-data-model.md` for every module, in each module's `Domain/` folder, with the keys, indexes, check constraints, collations and cascade it specifies (there is no row-version column; the status concurrency token is WP-01's convention, API-30); completing the entities WP-01 started; every notification kind of `02-rules/notifications.md` and every activity action of `02-rules/dashboard-and-activity.md` as enum members, so that no module package needs to add one; the regenerated `Initial` migration; schema-level tests. |
| **Read** | `03-data-model.md` (all), `05-architecture.md` (§3.3, §3.6, §3.8), the `02-rules/` chapters for the meaning of each field. |
| **Owns** | `api/Features/*/Domain/**` (every module), `api/Common/Persistence/Migrations/**`, `tests/Persistence/**`. |
| **Hands over** | each `api/Features/<Module>/Domain/**` to the package of that module (WP-10 to WP-18; Identity's to the integrator); the migrations and `tests/Persistence/**` to the integrator. |
| **Depends on** | WP-01 |
| **Landed when** | the migration applies to an empty PostgreSQL 18 database; the pending-model-changes check passes; the model test passes for the whole model; deleting an organization that has a row in every table removes every row; a test for each unique index and check constraint of `03-data-model.md` proves the database refuses the bad row. |

### WP-04 Reference slice: Departments

| | |
|---|---|
| **Scope** | The Departments slice end to end exactly as `05-architecture.md` §4 and §7 show it: the six use cases, the `OrganizationEndpoints` group, `OrganizationErrors`, the departments part of `OrganizationDemoSeed`, the integration tests, the page, the schema, the dialogs. Then the "recipes" sections of the three `AGENTS.md` files (add an endpoint, add a page, add a form, ask for a schema change, ask for a shared component) are written against this slice. |
| **Read** | `05-architecture.md` (§3 to §9), `02-rules/organization.md` (departments), `03-data-model.md` (departments), `04-security.md` (the departments rows of the permission matrix), `06-tooling.md` (agent files), `07-testing.md`, `09-demo.md` (the six departments), `10-interface.md`. |
| **Owns** | `api/Features/Organization/Departments/**`, `api/Features/Organization/OrganizationEndpoints.cs`, `api/Features/Organization/OrganizationErrors.cs`, `api/Features/Organization/OrganizationDemoSeed.cs`, `tests/Features/Organization/**`, `web/features/organization/**`, `web/app/(app)/admin/departments/**`, and, for the recipes sections only, the three `AGENTS.md` files. |
| **Hands over** | all of it to WP-10, except the `AGENTS.md` files, which return to the integrator. |
| **Depends on** | WP-02, WP-03 |
| **Landed when** | `pnpm verify` passes; the slice matches `05-architecture.md` §4 and §7; the recipes are in the agent files; a reviewer who reads only the agent files and the chapters can say where every file of a new slice goes. This landing opens stage 2. |

## 4. Module packages

Each module package owns its module on both sides and nothing else. The common rules below apply to every package in this section; the table of each package adds its own scope.

| ID | Requirement |
|---|---|
| WP-104 | A module package owns, for each of its modules: `api/Features/<Module>/**` (including `Domain/` after WP-03 lands, limited by ARCH-23 to behaviour, never mapped shape), `tests/Features/<Module>/**`, `web/features/<module>/**`, and the route folders the route table of `05-architecture.md` §6.2 assigns to it, including their full form pages (`new`, `[id]/edit`), except the guard layouts (`team/layout.tsx`, `admin/layout.tsx`, `admin/compensation/layout.tsx`), which stay with the integrator. It also owns its module's test data for the architecture tests: `tests/Features/<Module>/AccessMatrix.cs` (its matrix entries, `04-security.md` AUTHZ-20) and `tests/Features/<Module>/SweepMap.cs` (its entries of the ISO-18 type map), which the architecture tests discover. |
| WP-105 | A module package implements every requirement of its rules chapter, writes its module's `<Module>DemoSeed` to match `09-demo.md` (API-41), registers its daily duties as `IDailyTask` classes, and declares in `<Module>Errors.cs` exactly the codes the catalogue of `05-architecture.md` §3.5 gives its module. |
| WP-106 | A module package that consumes an interface of `Common/Contracts/` whose owner has not landed tests against a fake of it in its own test folder, and switches to the real implementation after the owner lands (its integration tests then run against the real one). |
| WP-107 | A module package's pages are built from the shared components; a missing component is requested from the integrator, never built privately in the feature if another module would need it. |

**Definition of done for every module package**

1. Every requirement of its rules chapter is implemented. Every calculation has unit tests with the chapter's worked examples; every state transition has a test for the allowed move and for a refused one; every row of the permission matrix of `04-security.md` that concerns the module has an integration test for an allowed and a refused caller (`07-testing.md` fixes the minimum).
2. The module's endpoints follow `05-architecture.md` §5, under the module's route prefixes only, and the contract files are regenerated and committed.
3. Every page of the route table owned by the package is built with its loading, empty, error and success states, and checked at 360, 768 and 1280 pixels in light and dark (`10-interface.md`).
4. Its demo seed produces the module's part of the story of `09-demo.md`, and each of the three demo people finds what `09-demo.md` says on every page of the module they can open.
5. `pnpm verify` passes on the branch rebased on the main branch.
6. No path outside the package's ownership is changed; every needed change elsewhere is listed as a request in the report.

**Checks every package runs**: `pnpm check` after each change (the fast loop of `06-tooling.md` and `07-testing.md`), and `pnpm verify` before reporting done. `verify` covers formatting, lint, type-check, the API build with warnings as errors, API unit, architecture and integration tests, web unit tests, the contract drift check, the pending-model-changes check and the dead-code check.

### WP-10 Organization

| | |
|---|---|
| **Scope** | Organization settings (`/admin/settings`), companies with their comments (`/admin/companies`, `/admin/companies/[id]`; the comments use the People module's `record-comments` endpoints through the generated client), departments (taken over from WP-04), the reporting line view and the org chart (`/org-chart`), the About page with milestones and board members (`/about`). The rest of `OrganizationDemoSeed`. |
| **Read** | `02-rules/organization.md`, `02-rules/cross-cutting.md`, the Organization section of `03-data-model.md`, `04-security.md`, `05-architecture.md`, `07-testing.md`, `09-demo.md`, `10-interface.md`. |
| **Owns** | per WP-104 for Organization; routes `/org-chart`, `/about`, `/admin/settings`, `/admin/companies/**`, `/admin/departments/**`. |
| **Reads** | People's entities (who is in a company or department, the reporting line). |
| **Depends on** | WP-04 |

### WP-11 People

| | |
|---|---|
| **Scope** | The employee record, the directory and the directory card, the profile with its private sections, adding and editing employees, employee numbers, invitations (sent by email when configured, otherwise a link to copy), the lifecycle actions "End employment", "Reactivate", "Cancel invitation", "Suspend access" and "Restore access", the account kind and the compensation permission (with the last-Admin rule), employee import (upload, server-side preview, all-or-nothing confirm), employee export (CSV and Excel), comments on records (`record-comments`, for employees and companies), self-service edits of contact details, emergency contact and picture, `IEmployeeDirectory`, and the people part of the command search. It calls every `IWaitingSteps` from the suspend, account-kind, reporting-manager and end-employment use cases (`02-rules/cross-cutting.md` X-47; faked until the owners land, WP-106). |
| **Read** | `02-rules/people.md`, `02-rules/cross-cutting.md`, the People section of `03-data-model.md`, `04-security.md` (data exposure levels, invitations, account kinds), `05-architecture.md`, `07-testing.md`, `08-self-hosting.md` (email, files), `09-demo.md`, `10-interface.md`. |
| **Owns** | per WP-104 for People; routes `/people/**`, `/admin/employees/**`; `web/features/people/components/command-search.tsx` (from WP-02). |
| **Depends on** | WP-04 |

### WP-12 Attendance

| | |
|---|---|
| **Scope** | Check-in and check-out on the server clock, the day's status and hours, the "Incomplete" day, the monthly summary and percentage, admin edits, attendance corrections and their approval by the manager of the person or an Admin, shifts with working days and the shortfall allowance, shift assignments over time, holiday sets and work on a holiday, the rule that a full-day leave and check-ins never share a day, `IWorkCalendar`, the `IProvisioningStep` that gives every new organization the default shift "Standard" (`05-architecture.md` §3.4), and the My team attendance page (direct reports' days, read-only), with its `team/…` list endpoints (`05-architecture.md` API-55). It implements `IWaitingSteps` for its request kinds (`02-rules/cross-cutting.md` X-47). |
| **Read** | `02-rules/attendance.md`, `02-rules/shifts-and-holidays.md`, `02-rules/cross-cutting.md`, the Attendance section of `03-data-model.md`, `04-security.md`, `05-architecture.md`, `07-testing.md`, `09-demo.md`, `10-interface.md`. |
| **Owns** | per WP-104 for Attendance; routes `/attendance/**`, `/team/attendance/**`, `/admin/attendance/**`, `/admin/shifts/**`, `/admin/holidays/**`. |
| **Reads** | Leave's entities (approved full-day leave on a date). |
| **Depends on** | WP-04 |

### WP-13 Leave

| | |
|---|---|
| **Scope** | Leave policies and who is in scope, the calendar leave year, grants, proration, carry-forward and the yearly reset, balances and manual adjustments, requests counted in working days through `IWorkCalendar` with half days, balance reservation by waiting requests, overlap refusal, approval routing, cancellation; its `team/…` list endpoints (`05-architecture.md` API-55). It implements `IWaitingSteps` for its request kinds (`02-rules/cross-cutting.md` X-47). |
| **Read** | `02-rules/leave.md`, `02-rules/cross-cutting.md`, the Leave section of `03-data-model.md`, `04-security.md`, `05-architecture.md`, `07-testing.md`, `09-demo.md`, `10-interface.md`. |
| **Owns** | per WP-104 for Leave; routes `/leave/**`, `/admin/leave/**`. |
| **Reads** | Attendance's entities (check-ins on a requested day). |
| **Depends on** | WP-04; WP-12 for `IWorkCalendar` (faked until it lands) |

### WP-14 Compensation

| | |
|---|---|
| **Scope** | Salary components, each person's pay structure, visibility of pay (own pay for everyone, others' pay only with the compensation permission), the read-only payslip preview for the current month, loan types, loans with their fixed status sequence. It implements `IWaitingSteps` for its request kinds (`02-rules/cross-cutting.md` X-47). |
| **Read** | `02-rules/compensation-and-loans.md`, `02-rules/cross-cutting.md`, the Compensation section of `03-data-model.md`, `04-security.md`, `05-architecture.md`, `07-testing.md`, `09-demo.md`, `10-interface.md`. |
| **Owns** | per WP-104 for Compensation; routes `/pay/**`, `/loans/**`, `/admin/compensation/**` (except its guard layout), `/admin/loans/**`. |
| **Depends on** | WP-04 |

### WP-15 Expenses

| | |
|---|---|
| **Scope** | Expense categories with custom fields, requests with items and receipts (through `IFileStore`; demo organizations pick built-in samples), the state machine, approval by the manager of the person or an Admin, marking paid (Admin), the summary; its `team/…` list endpoints (`05-architecture.md` API-55). It implements `IWaitingSteps` for its request kinds (`02-rules/cross-cutting.md` X-47). |
| **Read** | `02-rules/expenses.md`, `02-rules/cross-cutting.md`, the Expenses section of `03-data-model.md`, `04-security.md`, `05-architecture.md`, `07-testing.md`, `09-demo.md`, `10-interface.md`. |
| **Owns** | per WP-104 for Expenses; routes `/expenses/**`, `/admin/expenses/**`. |
| **Depends on** | WP-04 |

### WP-16 Assets and Documents

| | |
|---|---|
| **Scope** | Asset categories, types and assets, assignment and return, status following the holder, history. Employee document folders and types with custom fields, upload (or a built-in sample in a demo organization), verification, expiry computed by the system and the expiring list (computed on read), organization documents and folders. It implements `IWaitingSteps` for its request kinds (`02-rules/cross-cutting.md` X-47). |
| **Read** | `02-rules/assets.md`, `02-rules/documents.md`, `02-rules/cross-cutting.md`, the Assets and Documents sections of `03-data-model.md`, `04-security.md` (files), `05-architecture.md`, `07-testing.md`, `08-self-hosting.md` (storage), `09-demo.md`, `10-interface.md`. |
| **Owns** | per WP-104 for Assets and Documents; routes `/assets/**`, `/documents/**`, `/admin/assets/**`, `/admin/documents/**`. |
| **Depends on** | WP-04 |

### WP-17 Hiring and Exits

| | |
|---|---|
| **Scope** | Candidates, candidate tasks, the feedback provider's feedback requests (the tasks assigned to them, under Me, where they record feedback on that task only), job offers (release, validity, recording the answer once) and "Hire", which creates the employee through `IEmployeeDirectory`. Resignations filed by the person and terminations filed by an Admin, approval (after `IEmployeeDirectory.EnsureMayLeaveAsync`), withdrawal, the last working day, set through `IEmployeeDirectory.EndEmploymentAsync` (employment ends by date, `02-rules/exits.md` EXIT-22; no job), assets to recover (read from Assets' entities). It implements `IWaitingSteps` for its request kinds (`02-rules/cross-cutting.md` X-47). |
| **Read** | `02-rules/hiring.md`, `02-rules/exits.md`, `02-rules/cross-cutting.md`, the Hiring and Exits sections of `03-data-model.md`, `04-security.md`, `05-architecture.md`, `07-testing.md`, `09-demo.md`, `10-interface.md`. |
| **Owns** | per WP-104 for Hiring and Exits; routes `/exit/**`, `/feedback-requests/**`, `/admin/hiring/**`, `/admin/exits/**`. |
| **Reads** | Assets' entities (what the leaver still holds). |
| **Depends on** | WP-04; WP-11 for `IEmployeeDirectory` (faked until it lands) |

### WP-18 Engagement

| | |
|---|---|
| **Scope** | Announcements with audience, comments with one reply level, likes and mentions; praise; the notification list, unread count and mark as read, and the notification bell in the shell (the write side already exists in `Common/Notifications`); the audit trail view and the sign-in activity endpoint used by the dashboard card. |
| **Read** | `02-rules/announcements-and-praise.md`, `02-rules/notifications.md`, `02-rules/dashboard-and-activity.md` (audit trail and sign-in activity), `02-rules/cross-cutting.md`, the matching sections of `03-data-model.md`, `04-security.md`, `05-architecture.md`, `07-testing.md`, `09-demo.md`, `10-interface.md`. |
| **Owns** | per WP-104 for Announcements, Praise, Notifications and Activity; routes `/announcements/**`, `/praise/**`, `/notifications/**`, `/admin/activity/**`; `web/features/notifications/components/notification-bell.tsx` (from WP-02). |
| **Depends on** | WP-04 |

### WP-19 Self-hosting and public docs

| | |
|---|---|
| **Scope** | The API and web Dockerfiles, the self-hoster's `compose.yaml`, `.env.example`, `.dockerignore`, `deploy/` (the database init script, the backup and restore scripts), the README, `SECURITY.md`, and a self-hosting guide for operators, all as `08-self-hosting.md` specifies. It verifies that a first `docker compose up` on an empty machine leads to `/setup`, and that backup and restore work as documented; and, through the built images with `TENURE_CLIENT_IP_HEADER` unset and no proxy, that sign-in attempts carrying different client-sent `X-Forwarded-For` values share one rate-limit partition (`04-security.md` SEC-61). |
| **Read** | `08-self-hosting.md` (all), `05-architecture.md` (§3.13, §3.14, §6.3), `09-demo.md` (the demo settings, off by default), `06-tooling.md` (versions of base images). |
| **Owns** | `apps/api/Dockerfile`, `apps/web/Dockerfile`, `compose.yaml`, `.env.example`, `.dockerignore`, `deploy/**`, `README.md`, `SECURITY.md`, `docs/self-hosting.md`. |
| **Depends on** | WP-00 to start; it is finalized after WP-21, when every setting exists. |

## 5. Packages after the modules

### WP-20 Dashboard, home and My team

| | |
|---|---|
| **Scope** | The Admin dashboard and its cards, including the sign-in activity card; the employee home; the My team area (overview with who is away today, the approvals list for direct reports, the team calendar; the team attendance page is WP-12's). The home and team pages reuse other modules' endpoints through the generated client wherever one exists (balances, own requests, announcements, approve and reject); the Dashboard API module adds only what no module offers: counts and lists that span modules, computed from other modules' entities. The approvals list and calendar read the modules' `team/…` endpoints and Dashboard's `team/waiting` (`05-architecture.md` API-55). |
| **Read** | `02-rules/dashboard-and-activity.md`, `01-product.md` (the three areas), `04-security.md`, `05-architecture.md`, `07-testing.md`, `09-demo.md`, `10-interface.md`, and the rules chapters of the modules whose data a card shows. |
| **Owns** | per WP-104 for Dashboard; routes `/home/**`, `/team/page.tsx`, `/team/approvals/**`, `/team/calendar/**`, `/admin/dashboard/**`. |
| **Reads** | every module's entities. |
| **Depends on** | WP-10 to WP-18 |

### WP-21 Demo

| | |
|---|---|
| **Scope** | Demo provisioning and start-over in one request and one transaction through `IOrganizationFactory`'s `Demo` profile and every module's `IDemoSeed`, in the order recorded in `DemoSeedOrder.cs`; issuing the session of the chosen demo person and switching between the three; the cleanup hosted service and `DeleteDemoAsync`; the limits and their codes (`DemoErrors.cs`); the sample files in `apps/api/src/Samples/` and `GET /api/v1/demo/samples`; the development `seed` command; the `/demo` page with its provisioning, ready, busy and capacity states and the `/demo/ended` page; the demo bar; the landing route `/` (WEB-10); a test that provisions a demo organization and checks the story of `09-demo.md` for each of the three people, and one that provisions two in a row. It starts as soon as WP-03 has landed (provisioning skeleton, factory, cleanup, limits, the screens) and finishes once every module's seed has landed. |
| **Read** | `09-demo.md` (all), `04-security.md` (demo sessions and limits), `05-architecture.md` (§3.4, §3.5, §3.11, §5.8, §6.2), `08-self-hosting.md` (sample files), `07-testing.md`, `10-interface.md`. |
| **Owns** | `api/Features/Demo/**`, `apps/api/src/Samples/**`, `tests/Features/Demo/**`, `web/features/demo/**` (including the demo bar from WP-02), `web/app/(marketing)/**` (including `/demo/ended`). |
| **Depends on** | WP-03 to start its API paths; WP-02 to start its web paths (until WP-02 lands, `web/**` is WP-02's); WP-10 to WP-18 to finish |

## 6. Final package

### WP-22 Hardening and integration

| | |
|---|---|
| **Scope** | The end-to-end journeys of `07-testing.md` (including the demo flow with all three people); the two-organization sweep and write probe of `04-security.md`; a responsive and accessibility pass over every page against `10-interface.md`; the dead-code check clean; the `Initial` migration regenerated one last time by the integrator before the first tag; the screenshots for the README; a last read of every `AGENTS.md` against the code. |
| **Read** | every chapter. |
| **Owns** | `apps/web/e2e/**`, `compose.e2e.yaml`. Because every other package has landed, it may also change any module path to fix what it finds, each fix in its own commit with the module's scope. |
| **Depends on** | every other package |
| **Landed when** | `pnpm verify` and the end-to-end suite pass on the main branch; the owner has reviewed the demo with the three people. |

## 7. Ownership, collisions and handovers

### 7.1 Which packages are open at the same time

| Period | Open packages | Why their paths cannot overlap |
|---|---|---|
| After WP-00 | WP-01, WP-02, WP-19 | WP-01 owns only paths under `apps/api/src` and `apps/api/tests`; WP-02 only under `apps/web/src`; WP-19 only the files of its row, which no one else owns (WP-00 left `.dockerignore`, the Dockerfiles, `compose.yaml`, `.env.example`, `deploy/`, `README.md` and `SECURITY.md` uncreated for it). |
| After WP-01 | WP-02, WP-03, WP-19 | WP-03 owns `api/Features/*/Domain/**`, the migrations and `tests/Persistence/**`, all received from WP-01 or new; WP-02 stays under `apps/web/src`. |
| After WP-03 | WP-02 (finishing), WP-04 (once WP-02 lands), WP-19, WP-21 | WP-21 owns only `api/Features/Demo/**`, `apps/api/src/Samples/**` and `tests/Features/Demo/**` until WP-02 lands, and only then also `web/features/demo/**` and `web/app/(marketing)/**`; WP-04 only the Departments files listed in its row, after WP-02 has landed. |
| After WP-04 (the gate) | WP-10 to WP-18, WP-19, WP-21 | each module package owns its own module folders and the route folders the route table gives it; the route table assigns each path to exactly one package; guard layouts stay with the integrator; module seeds live in module folders, the seed order in `Features/Demo`. |
| After the modules | WP-20, WP-21 (finishing), WP-19 (finishing) | WP-20 owns only `Dashboard` folders and the `/home`, `/team` (overview, approvals, calendar) and `/admin/dashboard` routes; `/team/attendance` stays with WP-12, which has landed. |
| Last | WP-22 | alone. |

| ID | Requirement |
|---|---|
| WP-108 | No path is owned by two packages that are open at the same time. A path's owner changes only at a handover of §7.2. When the integrator adds a route, a route prefix or a package, it updates `05-architecture.md` and this chapter first, so the rule keeps holding. |

### 7.2 Handovers

| Path | From | To | When |
|---|---|---|---|
| `api/Common/**`, `api/Features/Setup/GetInstance.cs` | WP-00 | WP-01 | WP-00 lands |
| `web/**` | WP-00 | WP-02 | WP-00 lands |
| other WP-00 paths (root files, configuration, agent files, `Program.cs`, project files, `docs/development.md`) | WP-00 | integrator | WP-00 lands |
| `api/Features/Organization/Domain/**`, `api/Features/People/Domain/**`, `api/Features/Identity/Domain/**`, `api/Common/Persistence/Migrations/**` | WP-01 | WP-03 | WP-01 lands |
| other WP-01 paths (`api/Common/**`, Identity, Setup, `tests/Support/**`, `tests/Architecture/**`) | WP-01 | integrator | WP-01 lands |
| `tests/Features/<Module>/AccessMatrix.cs`, `tests/Features/<Module>/SweepMap.cs` (empty for a module with no endpoints yet) | WP-01 | that module's package (WP-104) | WP-01 lands |
| `tests/Architecture/permissions.golden.txt` | WP-01 | no package; regenerated by `pnpm gen:api` (WP-116) | WP-01 lands |
| `api/Features/<Module>/Domain/**` for each module | WP-03 | that module's package | WP-03 lands |
| `api/Features/Identity/Domain/**`, migrations, `tests/Persistence/**` | WP-03 | integrator | WP-03 lands |
| each route folder of `05-architecture.md` §6.2 (its placeholder) | WP-02 | the package in its "Package" column | WP-02 lands |
| `web/app/(marketing)/**`, `web/features/demo/components/demo-bar.tsx` | WP-02 | WP-21 | WP-02 lands |
| `web/features/notifications/components/notification-bell.tsx` | WP-02 | WP-18 | WP-02 lands |
| `web/features/people/components/command-search.tsx` | WP-02 | WP-11 | WP-02 lands |
| other WP-02 paths (`web/components/**`, `web/lib/**`, `web/proxy.ts`, root and group layouts, guard layouts, auth pages, `web/features/identity/**`, `web/features/setup/**`) | WP-02 | integrator | WP-02 lands |
| the Departments files, `OrganizationEndpoints.cs`, `OrganizationErrors.cs`, `OrganizationDemoSeed.cs`, `tests/Features/Organization/**`, `web/features/organization/**`, `web/app/(app)/admin/departments/**` | WP-04 | WP-10 | WP-04 lands |
| every path of a landed module package | that package | integrator | the package lands |

A receiving package keeps the stub's path, exported name and props (ARCH-26).

### 7.3 Shared files and the rule for each

| Shared thing | Why it would collide | Rule |
|---|---|---|
| `Program.cs` | every module registers endpoints and services | endpoint groups and their services are discovered (API-05, API-08); nobody edits it after WP-00 lands |
| `AppDbContext` | every module adds entities | no `DbSet` properties; configurations are discovered (API-27) |
| Entity shape, `Migrations/`, the model snapshot | every migration rewrites one snapshot file | integrator only (API-32, ARCH-23); `pnpm verify` fails on pending model changes |
| `Common/**`, including `Policies`, `Access` and `Common/Contracts/` | cross-cutting | WP-01 declares every interface of `05-architecture.md` §3.4 at once; afterwards integrator only, on request |
| Error codes | a central list would be edited by every module | one `<Module>Errors.cs` per module, holding the codes the catalogue of `05-architecture.md` §3.5 gives it; a new code is an integrator request; an architecture test checks prefixes, statuses and uniqueness (API-16) |
| What every new organization contains | setup and the tests need it | `IOrganizationFactory` is WP-01's; a module adds rows to every new `Minimal` organization only through an `IProvisioningStep` class in its own folder (WP-12's default shift); a demo organization gets all its rows from the `IDemoSeed` classes instead |
| Daily duties | several modules have one | each module adds an `IDailyTask` class; the host in `Common/Jobs` runs all (API-39) |
| Demo seed | every module has seed data | each module's `<Module>DemoSeed`; WP-21 owns only the order (`DemoSeedOrder.cs`) and the story test (API-41) |
| Notification kinds, activity actions | every module raises some | WP-03 defines every member from the rules chapters; a missing one is an integrator request |
| Test support | every module wants builder helpers | `ApiFactory`, the `TestOrganization` core and `AuthedClient` are WP-01's; a module's helpers are extension methods in its own test folder |
| `contracts/openapi.json`, `web/lib/api/generated/**`, `permissions.golden.txt` | every API change rewrites them | owned by no package; regenerated and committed by each package; never merged by hand (§8, WP-116) |
| Access matrix and isolation sweep map | every endpoint needs an entry | one `AccessMatrix.cs` and one `SweepMap.cs` per module in its own test folder, discovered by the architecture tests (WP-104) |
| `web/lib/routes.ts` and the navigation | every module has pages | written complete by WP-02 from the route table; modules never edit it |
| `web/components/**`, `globals.css` | the design system | WP-02, then integrator on request |
| Guard layouts (`team/layout.tsx`, `admin/layout.tsx`, `admin/compensation/layout.tsx`) | they protect several packages' pages | WP-02, then integrator |
| `(app)/layout.tsx` and the shell slots | the shell shows module data | the slot components live in module folders (WEB-33); the layout itself is the integrator's |
| package manifests, `Directory.Packages.props`, `BannedSymbols.txt`, lint, format, hook and commit configuration | any dependency or rule change | integrator only (ARCH-21, ARCH-22) |
| lock files (`pnpm-lock.yaml`, every `packages.lock.json`) | every dependency change rewrites them | they change only in the commit that adds or changes a dependency, by whoever adds it: WP-00 during the foundation, afterwards the integrator (ARCH-22); never merged by hand, regenerated by the restore or install command |
| `AGENTS.md` and `CLAUDE.md` files | rules evolve | integrator only (WP-04 writes the recipes once) |
| The specification and `GLOSSARY.md` | rules change | the owner approves; the integrator edits (ARCH-25) |
| `docs/development.md` | measured times change | integrator |

## 8. Generated contract files when two packages change the API

| ID | Requirement |
|---|---|
| WP-109 | Each package that changes the API runs `pnpm gen:api` and commits `contracts/openapi.json` and `web/lib/api/generated/**` in the same commit as the change. Its own web code cannot type-check without them. |
| WP-110 | The integrator merges one package at a time. Before merging, the package's branch is rebased on the current main branch. If the rebase conflicts in `contracts/` or `web/lib/api/generated/`, the conflict is resolved by taking either side of those paths and running `pnpm gen:api`, never by editing the files; then `pnpm verify` runs. Because the client is split by module tag, two module packages usually touch different generated files; the common conflicts are in `contracts/openapi.json` and the generated model index, and regeneration resolves both. |
| WP-111 | After each merge, the main branch's generated files are exactly what `pnpm gen:api` produces from the main branch's code. The drift check in `pnpm verify` proves it. |
| WP-116 | `permissions.golden.txt` (`07-testing.md` TEST-24) is regenerated, never hand-edited: a package that changes endpoints runs `pnpm gen:api`, which rewrites it from endpoint metadata, and commits it with the change; a rebase conflict in it is resolved as WP-110 resolves `contracts/`. |

## 9. Integration order

| ID | Requirement |
|---|---|
| WP-112 | The integration order is: WP-00; WP-01 and WP-02 in the order they finish; WP-03; WP-04; then WP-10 to WP-18 in the order they finish, except that WP-11 (People) and WP-12 (Attendance) are merged as soon as they are done, because WP-17 and WP-13 replace their fakes with them; WP-19 whenever it is done, and again when its final pass is done; WP-21's skeleton may be merged early and its finish after the last module; WP-20; WP-22 last. |
| WP-113 | Each merge is: rebase on main, regenerate the contract, `pnpm verify`, merge, `pnpm verify` on main. If `verify` fails on main after a merge, the next merge waits until it passes. |
| WP-114 | After WP-11 or WP-12 lands, the packages that faked its interface rebase and run their integration tests against the real implementation before they report done. |
| WP-115 | Until the first tag, the integrator regenerates `Initial` whenever an accepted shape change requires it (API-32); every open package then rebases. After the first tag, shape changes are additional migrations. |

## 10. Open points

1. **Size of WP-11 People.** It is the largest module package (record, lifecycle, invitations, account kinds, import, export, comments, command search). Recommendation: keep it whole, because its parts share the employee entity and its access rules; if it runs long, split employee import and export into a package of their own after WP-11's core has landed, with `api/Features/People/Import/**` and the import route as its paths; the full form pages of WP-104 stay with WP-11.
2. **WP-20 starting early.** The dashboard reads every module's entities and could start right after the gate against seeded data. Recommendation: start it after the modules, as planned, because its numbers depend on rules that the module packages may still correct; the cost is a short serial step near the end.
