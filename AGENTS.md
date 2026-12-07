# Tenure: rules for agents and contributors

Tenure is an open-source, self-hostable HR system with a live demo. The API is ASP.NET Core in
`apps/api`; the web app is Next.js in `apps/web`. It is demo-grade: when two designs work, take
the simpler one, because every extra layer is code someone must read, test and keep in step.

## Read first

1. This file, then the `AGENTS.md` of the app you are changing (`apps/api/AGENTS.md`,
   `apps/web/AGENTS.md`). The nearest file wins for its folder.
2. `docs/spec/README.md`, then the chapters your task names. Business rules are in
   `docs/spec/02-rules/<module>.md`; words are defined in `GLOSSARY.md`.
3. Never infer a business rule from code, from another project, or from habit. If the rule
   is not in `docs/spec/`, stop and ask (see "When to stop").

## Commands (run from the repository root)

| Command                                                     | Use it                                                           |
| ----------------------------------------------------------- | ---------------------------------------------------------------- |
| `pnpm install`                                              | once, and after a manifest changes (also installs the Git hooks) |
| `pnpm dev`                                                  | to run everything locally                                        |
| `pnpm check`                                                | after every change: the fast loop for what you touched           |
| `pnpm test:api -- --filter-namespace "*Features.<Module>*"` | one API module's tests                                           |
| `pnpm test:web -- related --run <files>`                    | the web tests related to changed files                           |
| `pnpm gen:api`                                              | after any change to an endpoint, a request or a response type    |
| `pnpm verify`                                               | before you report any work as done; it must pass                 |
| `pnpm e2e`                                                  | when you changed a screen that an end-to-end journey covers      |
| `pnpm db:reset`, `pnpm db:seed`                             | to get a fresh development database with the demo story          |

Versions live in `global.json`, `.node-version`, `package.json` files and
`Directory.Packages.props`; do not copy them anywhere else.

## Hard rules

Each rule says what enforces it. "Review" means only a person catches it, so be careful there.

1. The organization comes from the session, never from a route, query string or body, because
   accepting it from the request lets one organization read another's data. (source test,
   isolation tests)
2. Every table that holds an organization's data is organization-owned and filtered.
   (structural test)
3. Never bypass the organization filter outside the allow-listed files. (banned API, source test)
4. Every endpoint declares its access policy or is explicitly anonymous; there is no default
   "signed in is enough". (endpoint policy test)
5. Nobody approves their own request, and access checks go through the one access service,
   never an inline role comparison, because scattered checks are where holes appear.
   (authorization tests, review)
6. Business rules live in the API. The web app never decides what is allowed; it shows what
   the API's `can…` flags say, because a rule enforced only in the browser is not enforced.
   (review)
7. After changing an endpoint or a request or response type, run `pnpm gen:api` and commit
   `contracts/openapi.json`, `apps/web/src/lib/api/generated/` and
   `permissions.golden.txt` with the change. Never edit
   or hand-merge generated files; on a conflict, regenerate. (drift check in `pnpm verify`)
8. Read the clock only through `TimeProvider`, because tests and the demo control time.
   (banned API)
9. No secrets, ever: no `.env` file, no key, no token, no real person, company, domain or
   email address in code, seeds, fixtures, tests or docs. Use `example.com` addresses and
   invented names. (gitleaks and the deny-list in the pre-commit hook, review)
10. Do not create, edit or delete a migration, and do not change the mapped shape of an
    entity (columns, keys, indexes, relationships). Ask the integrator. One migration is
    owned by one person so that parallel work never collides on it. (pending-model-changes
    check)
11. Do not add, remove or upgrade a dependency. Ask the integrator with one line saying why
    the platform cannot do it, because the manifests and lockfiles are shared files and
    every package adds risk. (review at merge)
12. Edit only the paths your work package owns (`docs/spec/11-work-packages.md`). A change
    to a shared file is requested from the integrator, not made. (review at merge)
13. Do not add CI, a GitHub workflow, billing, an i18n library, a sign-in provider, telemetry,
    a new project, a new layer or top-level folder, or a second way of doing something that
    already has one way. These need a decision record first. (review)
14. Never bypass hooks (`--no-verify`, `LEFTHOOK=0`). Never push, publish, tag, deploy or
    change the licence unless the owner asks. (review)
15. A change of behaviour comes with its test in the same commit: a unit test for a rule or
    calculation, an integration test for each permission boundary of an endpoint, because a
    rule without a test is the first thing the next change breaks. (definition of done)
16. Never weaken a lint rule, analyzer severity, test or budget to make a change pass. A
    disable comment is allowed only on one line, with `-- <reason>`. (lint, review)

## Where things go

| You are adding                 | It goes in                                                                       |
| ------------------------------ | -------------------------------------------------------------------------------- |
| an API use case (one endpoint) | `apps/api/src/Tenure.Api/Features/<Module>/<Aggregate>/<VerbNoun>.cs`            |
| a calculation or rule check    | `Features/<Module>/<Module>Rules.cs`, with unit tests                            |
| an error code                  | `Features/<Module>/<Module>Errors.cs`                                            |
| a route registration           | `Features/<Module>/<Module>Endpoints.cs` (discovered automatically)              |
| demo data for a module         | `Features/<Module>/<Module>DemoSeed.cs`                                          |
| API tests                      | `apps/api/tests/Tenure.Api.Tests/Features/<Module>/`                             |
| a page                         | `apps/web/src/app/...` as the route table in `docs/spec/05-architecture.md` says |
| a component used by one module | `apps/web/src/features/<module>/`                                                |
| a component two modules need   | ask for it in `apps/web/src/components/shared/`                                  |
| a path string for a link       | `apps/web/src/lib/routes.ts` only                                                |
| a business rule's wording      | `docs/spec/02-rules/<module>.md` (changed by the owner, not by you)              |

## Recipes

Each recipe copies the Departments slice, the reference implementation on both sides. Read it
before writing a new module. The app files (`apps/api/AGENTS.md`, `apps/web/AGENTS.md`) repeat
each recipe step by step for their side.

Every file of a new slice, with its Departments example. `<Module>` is the module
(`Organization`), `<Aggregate>` the folder of one aggregate's use cases (`Departments`) and
`<Entity>` its entity (`Department`); in web paths the same names are kebab-case.

| File                                                                                      | Departments example                                                                                      |
| ----------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------- |
| one use case per endpoint: `Features/<Module>/<Aggregate>/<VerbNoun>.cs`                  | `Features/Organization/Departments/CreateDepartment.cs`                                                  |
| a response several use cases return: `<Aggregate>/<Entity>Response.cs`                    | `Departments/DepartmentResponse.cs`                                                                      |
| route groups and module services: `Features/<Module>/<Module>Endpoints.cs`                | `OrganizationEndpoints.cs`                                                                               |
| error codes: `Features/<Module>/<Module>Errors.cs`                                        | `OrganizationErrors.cs`                                                                                  |
| demo data: `Features/<Module>/<Module>DemoSeed.cs`                                        | `OrganizationDemoSeed.cs`                                                                                |
| entity behaviour, methods only: `Features/<Module>/Domain/<Entity>.cs`                    | `Domain/Department.cs` (`Change`)                                                                        |
| endpoint tests: `tests/Features/<Module>/<Aggregate>EndpointsTests.cs`                    | `DepartmentsEndpointsTests.cs`                                                                           |
| test builders: `tests/Features/<Module>/<Entity>Builders.cs`                              | `DepartmentBuilders.cs`                                                                                  |
| permission rows and sweep types: `tests/Features/<Module>/AccessMatrix.cs`, `SweepMap.cs` | `OrganizationAccessMatrix`, `OrganizationSweepMap`                                                       |
| demo seed test: `tests/Features/<Module>/<Module>DemoSeedTests.cs`                        | `OrganizationDemoSeedTests.cs`                                                                           |
| route: `app/(app)/<path>/page.tsx` (thin) and `loading.tsx`                               | `app/(app)/admin/departments/page.tsx`                                                                   |
| page component: `features/<module>/components/<aggregate>-page.tsx`                       | `departments-page.tsx`                                                                                   |
| dialogs: `components/<entity>-form-dialog.tsx`, `components/delete-<entity>-dialog.tsx`   | `department-form-dialog.tsx`, `delete-department-dialog.tsx`                                             |
| form schemas and their tests: `features/<module>/schemas.ts`, `schemas.test.ts`           | `features/organization/schemas.ts`                                                                       |
| cache invalidation: `features/<module>/hooks/use-invalidate-<aggregate>.ts`               | `use-invalidate-departments.ts`                                                                          |
| written by `pnpm gen:api`, never edited                                                   | `contracts/openapi.json`, `apps/web/src/lib/api/generated/`, `tests/Architecture/permissions.golden.txt` |

`Features/` is under `apps/api/src/Tenure.Api/`, `tests/` means `apps/api/tests/Tenure.Api.Tests/`,
and `app/` and `features/` are under `apps/web/src/`.

- **Add an endpoint:** write `<VerbNoun>.cs` like `CreateDepartment.cs` (request, validation,
  handler, policy, typed results); call its `Map` in `<Module>Endpoints.cs`; add its error codes
  to `<Module>Errors.cs`; write its integration tests in `<Aggregate>EndpointsTests.cs` (happy
  path, each rule violation, each permission boundary, another organization gets 404); add its
  rows to `AccessMatrix.cs`, and to `SweepMap.cs` the entity behind each new id in its route or
  request (TEST-27, TEST-26); run `pnpm gen:api`, then `pnpm check`.
- **Add a page:** confirm the route exists in `apps/web/src/lib/routes.ts`; keep `page.tsx`
  thin (metadata and one feature component, like `admin/departments/page.tsx`); build the
  feature component from the shared components (`PageHeader` first, then `DataTable`); fetch
  only through the generated hooks; check it at 360, 768, 1024 and 1440 px wide (UI-56), light
  and dark, with loading, empty, error and success states.
- **Add a form:** a zod schema in `schemas.ts` typed against the generated request with
  `satisfies z.ZodType<...>`, and a unit test beside it; react-hook-form with the zod resolver
  inside `FormDialog`, like `department-form-dialog.tsx`; map server errors with
  `applyProblemDetails`; the submit button is disabled while sending.
- **Ask for a schema change:** do not touch a `*Configuration.cs` or a migration. Write a
  request to the integrator in your package's report (WP-101): the entity, the column, key or
  index, and one line on why. Until it lands, add behaviour only (entity methods).
- **Ask for a shared component or a dependency:** do not build a private copy another module
  would need (WP-107) and do not edit a manifest. Write a request to the integrator in your
  report: the component in `apps/web/src/components/shared/` (or the package), its props, and
  one line on why the existing ones do not fit.

## After every change

Run `pnpm check`. It must pass before you continue. When you change an API surface, run
`pnpm gen:api` first.

## Definition of done

- `pnpm verify` passes, run by you, on the final state.
- Generated files are current and committed with the change that made them.
- Every behaviour you changed has a test; every screen you touched was checked as in "Add a
  page".
- Commits follow the convention: `type(scope): subject` (see `CONTRIBUTING.md`).
- Your report lists the commands you ran with their results, what you did not finish, and any
  question for the owner.

## When to stop and ask

Stop, do not guess, when: the rule you need is not in `docs/spec/`; two chapters of the
specification disagree; the change needs a path you do not own, a migration, a dependency or a
new folder; a test or check fails for a reason outside your change; or a check would only pass
by weakening it. Write the question with the file and requirement id you were reading.

## Writing

Plain English. Sentence case in interface text. Comments say why, not what. No commented-out
code. Docs are English.
