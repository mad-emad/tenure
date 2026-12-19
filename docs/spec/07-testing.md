# 07 · Testing

This chapter fixes how Tenure is tested: what is tested at which level, with which tools, how the database is provided, which structural tests guard organization isolation and authorization, what every module must cover at a minimum, the frontend tests, the few end-to-end journeys, the time budget of each, and the exact commands an agent runs after each change. Every implementer reads it before writing their first test; the foundation package builds the test infrastructure it describes. Tool versions are in [`06-tooling.md`](06-tooling.md); the rules being tested are in [`02-rules/`](02-rules/) and [`04-security.md`](04-security.md).

Requirement prefix: `TEST`.

The owner's priority (goal G10) is that agents are never slowed down by tests. Every choice below is weighed against speed and states its expected time. All times are estimates until the foundation package measures them (TEST-45); the budgets are limits, and when a measurement exceeds one, the suite is made faster, not smaller.

## 1. Principles

- **TEST-01.** Tests run against the real database engine (PostgreSQL 18.7), never an in-memory provider or SQLite, because organization isolation, constraints and SQL behaviour are exactly what must be proven, and those substitutes behave differently.
- **TEST-02.** No mocking library. Time comes from `FakeTimeProvider`; the two external ports (outgoing mail and the file store) each get one hand-written in-memory fake in the test support folder. Everything else is the real code.
- **TEST-03.** No markup snapshots, no screenshot comparisons, no coverage thresholds, no cross-browser runs. Each of them slows the loop or fails on changes that are not defects.
- **TEST-04.** Tests never share data and never reset the database: each test creates its own organization (section 3). That is what lets every test run in parallel.
- **TEST-05.** A test's name says the rule it proves in plain words (`Half_day_leave_costs_half_a_day`). When the test proves a requirement of this specification, it carries the requirement id as a trait (`[Trait("Req", "LEAVE-12")]` in C#, the id at the start of the `it` text in TypeScript), so a requirement can be traced to its test by search.

## 2. Levels

| Level | Covers | Tools | Database | Expected time | Runs in |
|---|---|---|---|---|---|
| **API unit** | Pure rule code: calculators, state transitions on entities, routing of approvals, date mapping. Table-driven `[Theory]` cases with a fake clock. | xUnit v3 on Microsoft Testing Platform; `FakeTimeProvider`; built-in `Assert` | none | under 3 s for about 300 cases | `pnpm check` (changed modules), `pnpm verify` |
| **API structural** | The guards of section 4 that inspect the model, the endpoint list and the source, without a database. | xUnit; the API host built in memory; reflection | none | under 3 s | `pnpm check` (always), `pnpm verify` |
| **API integration** | Every endpoint through real HTTP: happy path, each rule violation, each permission boundary; the generated cross-organization sweep and authorization matrix; unique constraints; import; provisioning and demo cleanup. | xUnit; `WebApplicationFactory<Program>`; real cookie sign-in | one server per run, one organization per test (section 3) | 20–45 s for about 250–400 tests in parallel | `pnpm check` (changed modules), `pnpm verify` |
| **Contract** | The OpenAPI document is current, the generated client is current, and the web app type-checks against it. | API build, Orval, `tsc` | none | 5–8 s after the API build | `pnpm check` when the contract changed, `pnpm verify` |
| **Web unit** | Formatters, zod schemas, permission and navigation helpers, the route table against the `app` folder, ProblemDetails mapping, URL-state codecs, status-label mapping, the area guards and the colour-contrast check (TEST-46). | Vitest, `environment: node` | none | under 5 s | `pnpm check` (related tests), `pnpm verify` |
| **Web component** | Only components with logic (section 7). | Vitest with `happy-dom` opted in per file, Testing Library | none | under 5 s | `pnpm check` (related tests), `pnpm verify` |
| **Lint self-test** | Every custom and plugin lint rule still reports its fixture (TOOL-41 in [`06-tooling.md`](06-tooling.md)). | Vitest running Oxlint | none | 2–4 s | `pnpm verify` |
| **End-to-end** | Nine journeys through the real stack, in a demo-on and a demo-off pass (section 8). | Playwright, Chromium only, `@axe-core/playwright` | the Compose stack's own, fresh per pass | 60–90 s | `pnpm e2e` only: before a release tag and by packages that touch a journey |
| **Packaging** | A fresh Compose stack builds, migrates, starts and reports healthy. | owned by [`08-self-hosting.md`](08-self-hosting.md) | bundled | minutes | before a release tag |

**TEST-06.** End-to-end and packaging tests are not part of `pnpm verify` and no hook runs them (see [`06-tooling.md`](06-tooling.md) 4.2), because they need the full stack and a browser. Everything else is.

## 3. API test infrastructure

### 3.1 Project and layout

**TEST-07.** There is one test project, `apps/api/tests/Tenure.Api.Tests`, an executable on Microsoft Testing Platform (selected in `global.json`). One project is the lightest layout, and with Microsoft Testing Platform a filtered run starts as fast as a small project would. Layout:

| Folder | Holds |
|---|---|
| `Support/` | the database fixture, `ApiFactory` and `TestHost` (the run's shared `ApiFactory`, an assembly fixture), `TestOrganization` builder, `AuthedClient`, `Problems`, the in-memory mail and file-store fakes, the resource-factory registry for the sweep |
| `Architecture/` | the structural tests of section 4 and their allow-list files |
| `Features/<Module>/` | `<Module>RulesTests.cs` (unit) and `<Aggregate>EndpointsTests.cs` (integration), split by use case (`ListDepartmentsTests.cs`) when a file passes 300 lines |

**TEST-08.** Namespaces follow folders (`Tenure.Api.Tests.Features.Leave`), so one module's tests are selected with `--filter-namespace`. Unit test classes carry `[Trait("Kind", "Unit")]` and integration test classes `[Trait("Kind", "Integration")]`, so either kind can be selected with `--filter-trait`. The exact filter syntax is confirmed by the foundation package on the pinned SDK and written into `docs/development.md` (TEST-45).

**TEST-09.** Test classes run in parallel (xUnit v3's default: one collection per class). A class that must not run in parallel (section 3.4) declares its own collection with parallelization disabled; there should be at most two such classes in the whole suite.

### 3.2 How the database is provided

**TEST-10.** One PostgreSQL 18.7 server serves the whole test run, chosen in this order:

1. If the environment variable `TENURE_TEST_DB` holds a connection string (to a role that may create databases), the tests use that server.
2. Otherwise the tests use the default connection string set in `tests/Support`, which points at the `test-db` service of `compose.dev.yaml` (in the tree of [`05-architecture.md`](05-architecture.md)): port 5433, image `postgres:18.7-alpine3.24`, data on `tmpfs`, and the server settings `fsync=off`, `synchronous_commit=off`, `full_page_writes=off`. `pnpm dev` starts it. This is the fast path: no container start at all.
3. If that server does not answer, `Testcontainers.PostgreSql` starts the same image with the same settings and `tmpfs`, with container reuse enabled (`WithReuse(true)` and `TESTCONTAINERS_REUSE_ENABLE=true`), so the container survives between runs.
4. If none of these works, the run fails at once with a message naming all three options. It never falls back to a substitute database.

`TENURE_TEST_DB` and the `test-db` service are documented in `CONTRIBUTING.md`, not in `.env.example`, which is the self-hoster's template ([`08-self-hosting.md`](08-self-hosting.md)). The test server is never the development database: its settings trade durability for speed, which is acceptable only for throwaway data.

**TEST-11.** One database per schema version. The fixture computes a short hash of the migration files and the model snapshot and uses the database `tenure_test_<hash>`. If it does not exist, the fixture creates it and applies the real migrations once (so the migration itself is tested on every schema change); if it exists, the run uses it as it is. Why: several agents work in parallel worktrees that share one test server; worktrees on the same schema can safely share a database (each test has its own organization), and a worktree on a different schema gets its own database instead of corrupting another's.

Because every test creates its own non-demo organization (TEST-14), the shared test database cannot keep the one-real-organization index of [`03-data-model.md`](03-data-model.md) DM-31. After applying the migrations to a new test database, the fixture drops `ux_organizations_is_demo` in that database only; no migration, development database or deployed database is affected. Test builders give every person an email unique across the run (the test organization's id in the local part, for example `ada.<organization id>@example.test`), so sign-in by email stays unambiguous among the many organizations. `SetupTests` and the test of the DM-31 index itself run against their own fresh database, which the fixture creates for that test class (`tenure_test_<hash>_<random suffix>`), migrates, leaves with the index in place, and drops when the class ends.

**TEST-12.** `pnpm test:db:prune` (a root script, TOOL-42 in [`06-tooling.md`](06-tooling.md)) drops every `tenure_test_*` database except the one for the current schema. Nothing drops them automatically, because another worktree may be using one; with `tmpfs` they also disappear when the test server restarts.

**TEST-13.** The database fixture is an xUnit v3 assembly fixture: created once per run, before the first test that needs it, and shared by all integration test classes. Unit and structural tests do not touch it, so a filtered unit run never waits for a database.

### 3.3 One organization per test

**TEST-14.** Every integration test begins by creating its own organization with `TestOrganization.CreateAsync(await host.ApiAsync(), ct)` on the run's shared `TestHost`, which calls the same factory as setup and demo provisioning, `IOrganizationFactory.CreateAsync(profile)` of [`05-architecture.md`](05-architecture.md), with the `Minimal` profile (a non-demo organization, so password sign-in works; TEST-11 says why the shared database allows many of them). That profile creates exactly the list 05 gives for setup: the organization (time zone, currency), its first company, the default shift "Standard" (Monday to Friday, contributed by the shifts module's provisioning step), and the first Admin with an employee record and an account, who holds the compensation permission (decision D20). Everything else a test needs it adds with builder methods, the core ones on `TestOrganization` (`AddPersonAsync(ct, name, …)`) and each module's as extension methods in its own test folder (`AddDepartmentAsync(name, ct)` in `DepartmentBuilders.cs`). Creating a minimal organization must take **under 50 ms**; the `Demo` profile (the full 41-person story of [`09-demo.md`](09-demo.md)) is used only by the provisioning tests, the isolation sweep and end-to-end.

**TEST-15.** Arrange through the builders (which write through the application's own context, scoped to the test's organization); act through HTTP; assert through HTTP responses, and through the context only when the effect has no read endpoint (for example an audit entry). Acting through HTTP is what exercises routing, validation, policies, the organization filter and the error model together.

**TEST-16.** Sign-in in tests is the real cookie sign-in. The test host sets Identity's password-hashing iteration count to 1 (test host only; production keeps the framework default), so a sign-in costs a few milliseconds. `await AuthedClient.ForAsync(person, ct)` signs the person in once per test and keeps the cookie; it sends the `Origin` header the origin check expects. Tests therefore cover the real session, security stamp and organization resolution, not a test-only authentication scheme.

### 3.4 Time

**TEST-17.** The test host registers one `FakeTimeProvider` fixed at **2027-03-10 10:00 UTC** (a Wednesday, away from month and year boundaries) for the whole run and never advances it, because the host is shared by tests running in parallel. Integration tests express dates relative to that instant through a helper (`Clock.Today.AddDays(…)`).

**TEST-18.** Behaviour that depends on time moving (the yearly leave reset, document expiry, invitation and reset-link expiry, the 4-hour demo lifetime and its cleanup) is tested in two ways: the rule or service method directly, in unit tests with their own `FakeTimeProvider`; and at most one integration class per such behaviour that builds its own `ApiFactory` with its own clock, in a non-parallel collection.

**TEST-19.** Hosted background services (demo cleanup, scheduled resets) do not start in the test host. Their work is a public method on the service that the tests call directly, so no test ever waits for a timer.

## 4. Structural guards: isolation and authorization by construction

The worst failures a multi-organization HR system can have are one organization reading another's data and a person doing what their access does not allow. These tests are written once, in the foundation package, and then cover every module that is added later without anyone remembering to extend them. The mechanisms they check are defined in [`04-security.md`](04-security.md).

| ID | Guard | Level | Fails when |
|---|---|---|---|
| **TEST-20** | Entity filter test | structural | an entity in the EF model is not organization-owned (`ITenantOwned`) or has no organization query filter, unless it is in `Architecture/allowed-global-entities.txt`, which holds exactly the set of [`03-data-model.md`](03-data-model.md) DM-172: `organizations`, `data_protection_keys` and the Identity framework tables. This is `TenantModelTests` of [`04-security.md`](04-security.md) ISO-16. Adding a table without isolation breaks the suite. |
| **TEST-21** | Endpoint policy test | structural | an endpoint has neither a named authorization policy nor an explicit anonymous marker; or an anonymous endpoint is not in `Architecture/allowed-anonymous-endpoints.txt`. That file equals the anonymous table of [`04-security.md`](04-security.md) AUTHZ-02, line for line; a change to one is a change to both. Carried by `EndpointMetadataTests` (ISO-17). |
| **TEST-22** | No organization id from the request | structural | any request type bound by an endpoint (route values, query, body) has a property or parameter named `OrganizationId` (or ending in it), because the organization comes only from the session. Part of `EndpointMetadataTests` ([`04-security.md`](04-security.md) ISO-17), which also checks the audit-field names of SEC-83. |
| **TEST-23** | Filter-bypass allow-list | structural (source scan) | `IgnoreQueryFilters`, or a suppression of the banned-API error `RS0030`, appears in a file not listed in `Architecture/allowed-filter-bypass.txt` (TOOL-27 in [`06-tooling.md`](06-tooling.md); the files are those [`04-security.md`](04-security.md) ISO-11 and ISO-15 permit, `Common/Persistence/MigrateCommand.cs` (the privilege statement of [`08-self-hosting.md`](08-self-hosting.md) HOST-47) among them, plus `Common/Hosting/ConsoleOutput.cs`, whose suppression covers `System.Console` only). Part of `EndpointMetadataTests` (ISO-17). |
| **TEST-24** | Permission golden file | structural | the access table rendered from the endpoint metadata differs from the checked-in file `apps/api/tests/Tenure.Api.Tests/Architecture/permissions.golden.txt`, which this chapter defines: one line per endpoint, `METHOD route policy` (the policy name of [`04-security.md`](04-security.md) AUTHZ-03, or `Anonymous`), sorted by route then method, LF line endings. The file is regenerated, never hand-edited: `pnpm gen:api` runs this test in update mode (`TENURE_UPDATE_GOLDEN=1`), which rewrites the file from the endpoint metadata ([`06-tooling.md`](06-tooling.md) TOOL-42), and a package that changes endpoints commits it with the change; a merge conflict in it is resolved by regenerating. A changed permission then appears as a diff a reviewer must accept, instead of slipping through. |
| **TEST-25** | Module boundaries | structural (reflection) | a type in one module references another module's use cases, rules or endpoints. It may reference another module's `Domain` types and the interfaces in `Common/Contracts`, nothing else, so modules built in parallel cannot call into each other's half-built code. |
| **TEST-26** | Cross-organization sweep | integration (generated) | any step of the two-organization sweep `CrossOrganizationSweepTests` fails, exactly as [`04-security.md`](04-security.md) ISO-18 specifies: two organizations provisioned with the `Demo` profile, a warm-up, every route id and body id of organization A sent as B, lists searched for A's ids, a checksum of A's rows, and a completeness map that fails on an unknown route or member. The map's entries come from one file per module, `apps/api/tests/Tenure.Api.Tests/Features/<Module>/SweepMap.cs`, which the sweep discovers; a module that adds an endpoint or a member adds its entry there. It reuses provisioning and needs no factory per type; `Support/ResourceFactories` is used only by the per-module tests of TEST-28 and TEST-29. |
| **TEST-27** | Authorization matrix | integration (generated) | for every endpoint and every actor below, the outcome differs from the expected one in the permission table of [`04-security.md`](04-security.md); an endpoint missing from that table also fails. The expected outcomes are written per module in `apps/api/tests/Tenure.Api.Tests/Features/<Module>/AccessMatrix.cs` (the module's rows of that table, AUTHZ-20), which the test discovers; a module that adds an endpoint adds its rows there. Actors: anonymous; an Employee with no direct reports; a manager of the person concerned (an Employee with direct reports); an Admin without the compensation permission; an Admin with it. |
| **TEST-28** | Resource-level boundaries | integration (per module) | written by each module, for each endpoint that touches a person's record: self; a peer (same organization, not their manager); the person's manager; a manager of someone else; Admin; and, for every approval, "nobody approves their own request"; for every Admin or compensation action on a person, the same action by that person on their own record is refused with the self-change code ([`02-rules/cross-cutting.md`](02-rules/cross-cutting.md) X-48, [`04-security.md`](04-security.md) AUTHZ-14). A record of the caller's own organization that they may not read answers `403`; a record that does not exist or belongs to another organization answers `404` ([`04-security.md`](04-security.md) AUTHZ-05, AUTHZ-08). |
| **TEST-29** | Repeat after a warm list | integration (per module) | each module's boundary cases are run a second time after an authorized caller has loaded the same list, so that any result cached without the caller's access shows up as a leak. |

**TEST-30.** Race and integrity cases are written with the feature they belong to, only where a rules chapter names the risk, and never through a general concurrency harness (goal G12). The expected ones: two approvers deciding the same request at once (exactly one succeeds; the other gets `409 common.state_changed` with `currentStatus`, [`05-architecture.md`](05-architecture.md) API-18, API-30); an invitation or reset link used twice (the second use fails); provisioning retried after a failure (no half-built organization remains); an access change taking effect on the person's next request (security stamp); a write to a demo organization at the moment it expires.

## 5. Minimum coverage per module

**TEST-31.** Every module's tests cover at least:

1. **Every worked example** in its rules chapter, as a unit-test case with the same inputs and expected result. A worked example is the specification's own test vector; if the code disagrees with it, the code is wrong or the chapter must be changed by the owner.
2. **Every state transition** in its state tables: each allowed transition by each actor allowed to trigger it, and each refused transition (wrong state, wrong actor, self-approval), with the exact error code.
3. **Every row of the permission matrix** that concerns its endpoints, through TEST-27, plus its resource-level cases (TEST-28, TEST-29).
4. **Every listed edge case** in its rules chapter, with the expected result.
5. **One integration test per endpoint** for the happy path, one per rule violation (asserting the status code and error code), and the cross-organization 404 (generated by TEST-26).

**TEST-32.** The table below names the calculations and behaviours each module must have tests for in addition to the general list, because they are where defects are most likely. The rules themselves, and their worked examples, are in the named chapter.

| Module (rules chapter) | Must be covered by unit tests | Must be covered by integration tests |
|---|---|---|
| Organization ([`organization.md`](02-rules/organization.md)) | mapping of instants to calendar dates in the organization's time zone, including a date that differs from UTC | settings changes are Admin-only; companies and departments refused when in use; reporting-line cycles refused |
| People ([`people.md`](02-rules/people.md)) | employee-number sequencing (prefix and counter, never reused, import continues above the highest); lifecycle states Invited → Active → Ended and back by "Reactivate" | "Cancel invitation" removes only a never-activated person with no history; "Suspend access" blocks sign-in at once; the last Admin cannot be removed, demoted or suspended; an employee edits only contact details, emergency contact and picture; import accepts `.xlsx` only and is preview then all-or-nothing, matched by employee number; nobody suspends, ends, reactivates or cancels their own record (X-48) |
| Shifts and holidays ([`shifts-and-holidays.md`](02-rules/shifts-and-holidays.md)) | one shift at a time (a new assignment ends the previous one the day before); weekend per shift; holiday lookup | a new employee gets a shift on creation |
| Attendance ([`attendance.md`](02-rules/attendance.md)) | the day status with the shortfall allowance (full day, half day, absent), overnight shifts, "Incomplete" for a missing check-out, holiday with hours × multiplier, the label order holiday → leave → weekend → worked → absent; attendance percentage with a half day as 0.5 and approved leave excluded | check-in uses the server clock; a check-in on an approved full-day leave is refused; an approved correction replaces the original check-ins and records the removed times in the approval history |
| Leave ([`leave.md`](02-rules/leave.md)) | days counted in working days of the employee's shift, skipping holidays; half days (morning or afternoon, 0.5); the proportional grant for a mid-year joiner rounded to the nearest half day; monthly accrual rounded to two decimals with the remainder added in the last month so the yearly total is exact (for example 20 days a year: eleven grants of 1.67 and a last one of 1.63); the yearly reset with and without a carry-forward number; "never resets" accumulation; waiting requests reserving balance; no proration when someone leaves or loses eligibility | an over-balance paid request is refused and unpaid leave is not; a day cannot be requested twice; leave over existing check-ins is refused; the employee cancels their own waiting request; an approver cancels approved future leave and the days return; a cancelled request is kept as `Cancelled`; approved leave is cancelled whole, never partly; approval routing (a manager's own request goes to their manager or an Admin; no manager goes to the Admins); automatic approval when no one else is eligible, as [`cross-cutting.md`](02-rules/cross-cutting.md) X-47 defines |
| Compensation and loans ([`compensation-and-loans.md`](02-rules/compensation-and-loans.md)) | the payslip preview for the current month (earnings, deductions, net) from the pay structure, with the chapter's worked examples; the loan sequence Waiting → Approved → Paid out → Completed or Rejected | a person sees only their own pay; an Admin without the compensation permission sees no one else's pay; nobody changes their own Compensation, and only a holder grants or removes the compensation permission, the last holder never losing it (X-48); amount and terms are frozen once a loan is approved; an approved loan cannot be cancelled; nobody files a loan for someone else; the sole Admin's own loan is approved automatically (X-47) and that Admin may then record it paid out and completed, each step audited (decision D64) |
| Expenses ([`expenses.md`](02-rules/expenses.md)) | the states Waiting → Approved → Paid and Waiting → Rejected | editable and withdrawable only while waiting, and a withdrawn request is deleted; nobody files an expense for someone else; the manager or an Admin approves; only an Admin marks paid and the paid date is recorded automatically; automatic approval and marking paid when no one else is eligible (X-47) |
| Assets ([`assets.md`](02-rules/assets.md)) | status follows the holder | marking a held asset Lost, Disposed or Under maintenance returns it and names the holder in the history |
| Documents ([`documents.md`](02-rules/documents.md)) | expiry computed by the system; "expiring within 30 days" | verified or rejected once, by an Admin; a new upload follows a rejection; an Admin deletes any employee document, the person deletes their own only while Waiting or Rejected, and every deletion is audited (decision D67); demo organizations accept only the built-in sample files |
| Hiring ([`hiring.md`](02-rules/hiring.md)) | the offer's states | the candidate's answer is recorded once for a released, still valid offer; "Hire" creates the employee from the accepted offer; candidate tasks: an Admin assigns one to any employee, who sees it under Me as a feedback request and records feedback on that task only, and on nothing else in hiring (decision D63) |
| Exits ([`exits.md`](02-rules/exits.md)) | the exit states | an approved exit sets the end date; no sign-in after the last day; a resignation filed by the employee can be withdrawn while waiting (and is then deleted); a termination is filed by an Admin; no exit email is sent |
| Announcements and praise ([`announcements-and-praise.md`](02-rules/announcements-and-praise.md)) | live audience scope | only Admins post; the author edits; the author or an Admin deletes; praise never to oneself and removable by the giver or an Admin |
| Notifications ([`notifications.md`](02-rules/notifications.md)) | who is notified for each event | a person reads only their own notifications |
| Dashboard and activity ([`dashboard-and-activity.md`](02-rules/dashboard-and-activity.md)) | figures on a known data set | the audit trail is Admin-only; each state change writes its entry in the same save; birthdays and work anniversaries appear on the home page for anyone signed in, with day and month only, never the year or an age (decision D66) |
| Sign-in, sessions, setup ([`04-security.md`](04-security.md)) | password and link rules | sign-in, sign-out, reset and invitation links (single use, expiry; completing one does not sign in), lockout; the setup page exists only while no non-demo organization exists and the demo is disabled, and needs the setup code; an Admin never sets a password; in a demo organization links are issued and shown but following one is refused (decision D62); the invitation preview (`POST /api/v1/invitations/preview`, [`04-security.md`](04-security.md) SEC-87) answers only the display name and organization name for a valid token, changes nothing (the token still accepts afterwards), answers `400 identity.link_invalid` for an unknown, used, revoked or expired token and `403 demo.feature_disabled` for a valid token of a demo organization ([`04-security.md`](04-security.md) SEC-40), and shares the acceptance rate limit (decision D70) |
| Demo ([`09-demo.md`](09-demo.md)) | every demo date is relative to the provisioning day | provisioning produces the same story for every visitor: a test asserts a few fixed names and counts, so an upgrade of the data generator that changes the story fails; the three demo people and their linked requests exist; the per-address limit (3 new demos an hour) and the global cap; cleanup deletes an organization after 4 hours and leaves others untouched; a demo organization never sends email |
| Export ([`cross-cutting.md`](02-rules/cross-cutting.md)) | CSV escaping | CSV and Excel files contain exactly the rows the caller may see |

## 6. API tests: what each must not do

**TEST-33.** An API test never: sleeps or waits on a timer; depends on another test's data or on execution order; reads the real clock; calls the network (mail and files go to the fakes); asserts on log text (a test may assert on the structured values of a log entry, such as the status of a request line, D76); uses a fixed id or a fixed unique value (names are generated per test and emails are unique across the run, TEST-11, because tests share a database); or leaves a test marked as skipped without a reason that names an open point.

## 7. Frontend tests

**TEST-34.** Vitest runs with `environment: "node"` by default; a test file that needs a DOM opts in with `// @vitest-environment happy-dom` on its first line. Most web tests need no DOM, and the DOM costs startup time. Test files sit beside the code as `*.test.ts` or `*.test.tsx`.

**TEST-35.** Web unit tests cover at least: the date, number, currency and duration formatters; every zod form schema's accept and reject cases; `applyProblemDetails` (field errors land on the right fields, other errors become a form error); the table-state URL codecs; the status-label mapping (every status of every module has a label and a tone); the navigation helpers that decide which areas (Me, My team, Organization) a person sees; and a **route-table test** that every path in `src/lib/routes.ts` has a page under `src/app` and every page has a route-table entry.

**TEST-46.** Two further web unit tests are required by other chapters:

- `apps/web/src/lib/session/area-guards.test.ts` is the web guard test of [`04-security.md`](04-security.md) AUTHZ-26: for each guarded route group, a session whose flag is false gets the not-found page, and the navigation built for that session has no link into the group.
- `apps/web/src/styles/contrast.test.ts` reads the token values from the stylesheet and checks every token pair [`10-interface.md`](10-interface.md) UI-05 lists (each `-foreground` against its `-subtle` and against `background`, 4.5:1, both themes), and the text and focus-ring pairs of A11Y-05. It does not test the grey input outline or the lavender lines: they keep their colours as the documented exception to the 3:1 non-text guideline (decision D65, [`10-interface.md`](10-interface.md)).

**TEST-36.** Web component tests exist only for components with logic: the shared `DataTable` (paging, sorting and filter state round-trip through the URL; desktop and narrow layouts), the form dialog with server-error mapping, the demo bar (switches between the three demo people), and the confirmation dialog (typing the record's name enables an irreversible delete). Components receive data as props; no network is mocked. About ten component tests in total.

**TEST-37.** No test for a page that only composes shared components and generated hooks; the type-checker, the contract check and end-to-end cover those.

## 8. End-to-end tests

**TEST-38.** Playwright, Chromium only, against the production images. The stack is `compose.yaml` plus `compose.e2e.yaml` at the repository root (in the tree of [`05-architecture.md`](05-architecture.md), owned by WP-22), which adds Mailpit, points SMTP at it, and uses a fresh volume per run. It runs in two passes, because setup is closed whenever the demo is enabled ([`08-self-hosting.md`](08-self-hosting.md)):

- **Demo on** (`TENURE_DEMO_ENABLED=true`): journeys 1, 2, 3, 5, 6, 7 and 8.
- **Demo off** (`TENURE_DEMO_ENABLED=false`, a fresh volume): journey 4, then journey 9.

No video and no trace on success; trace on first retry only; one retry. Two to four workers, each demo journey in its own browser context and its own demo organization, so the demo-on journeys run in parallel; the demo-off pass is serial. Viewports: 360 × 800 for the phone journeys and 1280 × 800 for the rest ([`10-interface.md`](10-interface.md) UI-64), and every visited page is asserted to be no wider than the viewport. Total budget **60–90 s** for both passes once the stacks are up; starting the stacks is not counted.

**TEST-39.** The journeys (nine; journey 9 belongs to the demo-off pass):

| # | Journey | Proves |
|---|---|---|
| 1 | **The demo story with all three people.** Landing → "Try demo" → provisioning screen shows progress → choose the individual contributor → their leave request is waiting → switch with the demo bar to the team lead → approve it in My team → switch back → the contributor's request is approved and the balance has changed. Then switch to the team lead's own expense, waiting → switch to the HR Admin → approve and mark it paid → switch to the team lead → it shows paid. | provisioning, the three demo people and the demo bar, approvals from both sides, balance arithmetic end to end |
| 2 | Check in and check out as the contributor; the day shows as worked with its hours. | attendance through the real server clock |
| 3 | In a demo organization, the HR Admin invites a person; no email is sent and the invitation link is shown to copy; opening the link shows the page explaining that passwords are not set in the demo, with no password form (decision D62). | demo links are issued and shown, following them is refused |
| 4 | Self-hosted first run (demo off): on a fresh database, the setup page accepts the setup code and creates the organization and first Admin; sign out; "forgot password" sends an email that arrives in Mailpit; the link resets the password; the person is sent to `/sign-in`, signs in and lands on `/admin/dashboard`. | first-run setup, SMTP sending, password reset |
| 5 | Two visitors, two demos: a record's URL from visitor A, opened in visitor B's session, shows the not-found page. | organization isolation through the whole stack |
| 6 | Phone viewport (360 × 800): the contributor checks in and submits a leave request. | the responsive layout on the most-used flows |
| 7 | Accessibility: an axe scan on the employee home, the people list, the leave request form and the approvals list reports no serious or critical violation. | the accessibility baseline of [`10-interface.md`](10-interface.md) |
| 8 | Right-to-left: the employee home rendered with `dir="rtl"` set on `<html>` has no horizontal overflow and the sidebar sits on the right. | right-to-left readiness without any translation (no screenshot comparison) |
| 9 | Invitation (demo off, after journey 4): the Admin invites a person; the email arrives in Mailpit; the link opens the activation page, which greets the person by name and shows the organization's name (decision D70); the person sets a password, is sent to `/sign-in`, signs in and lands on `/home`. | invitation flow, "an Admin never sets a password", completing a link does not sign in ([`04-security.md`](04-security.md) SEC-24) |

**TEST-40.** Journeys find elements by role and accessible name, never by CSS class or test-only ids where a role exists, so they also check that the controls are named.

## 9. Run times and budgets

| Run | Budget (warm) | Ceiling |
|---|---|---|
| `pnpm check` after a typical change | 15 s | 60 s |
| One module's API tests (unit and integration) | 2–8 s | 15 s |
| Full API suite | 30–45 s | 90 s |
| Web unit and component tests | 5–10 s | 20 s |
| `pnpm verify` (everything except end-to-end) | 90 s | 180 s |
| Pre-commit hook | 2 s | 5 s |
| `pnpm e2e`, stack already up | 60–90 s | 150 s |
| Creating a minimal test organization | 50 ms | 100 ms |

**TEST-41.** When a measured run exceeds its ceiling, the response is, in this order: find the slow tests (the runners print durations) and make them cheaper (less arranged data, no repeated sign-ins); make sure the test server is the `tmpfs` one; then raise parallelism. Moving checks out of `verify`, skipping tests or raising a ceiling needs the owner's decision.

## 10. The inner loop an agent runs after each change

**TEST-42.** `pnpm check` runs `scripts/check.mjs`. It finds the changed files (the union of uncommitted changes, untracked files and commits since the merge-base with `main`) and runs only what those files can break:

| If the change touches | `pnpm check` runs | Expected time (warm) |
|---|---|---|
| any `.ts`, `.tsx`, `.css`, `.json`, `.md` file | `oxfmt` on those files (writes) | under 1 s |
| any file under `apps/web/src` | `oxlint --deny-warnings` on the changed files (type-aware); `pnpm typecheck` (incremental); `vitest related --run <changed files>` | 4–8 s |
| any `.cs` file | `dotnet csharpier format` on those files; `dotnet build apps/api/tests/Tenure.Api.Tests --no-restore` (incremental, warnings are errors; builds the API as its reference and writes `contracts/openapi.json`) | 5–15 s |
| a file under `Features/<Module>/` of the API | the API's structural tests and that module's tests: `dotnet test --project apps/api/tests/Tenure.Api.Tests --no-build --filter-namespace "*Features.<Module>*"`, plus `--filter-namespace "*Architecture*"` | 3–10 s |
| a file under the API's `Common/` | the whole API suite (cross-cutting code can break any module) | 30–45 s |
| `contracts/openapi.json` changed after the build | `pnpm gen:api` (the build is already current, so only Orval and the golden-file rewrite of TEST-24 do work), then `pnpm typecheck` | 4–6 s |
| a file under `apps/api/tests/` only | the tests in the changed files' namespaces | 3–10 s |

**TEST-43.** The same steps can be run by hand when an agent wants a narrower run:

```text
# API: one module, unit and integration (test:api builds incrementally first)
pnpm test:api -- --filter-namespace "*Features.Leave*"

# API: one module, unit only
pnpm test:api -- --filter-namespace "*Features.Leave*" --filter-trait "Kind=Unit"

# API surface changed (endpoint, request or response type)
pnpm gen:api
pnpm typecheck

# Web
pnpm exec oxlint --deny-warnings apps/web/src/features/leave/leave-form.tsx
pnpm typecheck
pnpm test:web -- related --run apps/web/src/features/leave/leave-form.tsx
```

These are the commands as specified; the foundation package confirms the Microsoft Testing Platform filter syntax on the pinned SDK and corrects this block and `scripts/check.mjs` together if it differs.

**TEST-44.** Before reporting any work as done, the agent runs `pnpm verify` (see [`06-tooling.md`](06-tooling.md) 4.4), and `pnpm e2e` if the change touched a screen in a journey of section 8.

What keeps the loop fast, in one place: the test server is already running and on `tmpfs` (TEST-10); nothing is reset between tests (TEST-04); unit and structural tests never wait for the database (TEST-13); the test project runs on Microsoft Testing Platform with no separate test host; sign-in is cheap in tests (TEST-16); Vitest uses the Node environment unless a file asks for a DOM (TEST-34); Oxlint and `tsc` 7 are native and incremental; end-to-end tests are out of the loop (TEST-06).

## 11. What the foundation package measures

**TEST-45.** Before parallel work starts, the foundation package measures and writes into `docs/development.md`:

1. Cold and warm times of: one module's filtered API tests, the full API suite, `pnpm typecheck`, the Vitest suite, `pnpm check` for a one-file change on each side, `pnpm verify`, and `pnpm e2e`.
2. The exact Microsoft Testing Platform filter syntax for namespace and trait on the pinned SDK (TEST-08, TEST-43).
3. The time to create a minimal test organization (TEST-14).
4. That container reuse works on the owner's Windows machine, and that the `TENURE_TEST_DB` path works without any container engine.
5. That two worktrees on different schema versions run their suites at the same time against one test server without interfering (TEST-11).

If any measurement exceeds its ceiling in section 9, the foundation is not done.

## Open points

None. The points raised earlier (setup and the demo on one stack, the permission golden file, the concurrency response, the minimal provisioning profile) are settled in TEST-38, TEST-24, TEST-30 and TEST-14.
