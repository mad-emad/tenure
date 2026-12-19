# 05 Architecture

This chapter fixes the structure of the Tenure repository and of its two applications: where every kind of file goes, how the API is built (one project, Minimal APIs, one file per use case), how the web app is built (route groups shaped by the three areas, one origin, a generated client with TanStack Query), the API contract between them, and the naming conventions of both stacks. It ends with one complete worked example on each side, the Departments slice, which every module copies.

Every implementer reads this chapter. Read it with [`01-product.md`](01-product.md) (what the product is), [`04-security.md`](04-security.md) (who may do what, and how isolation between organizations is enforced) and [`06-tooling.md`](06-tooling.md) (the tools, their versions and their rules). Where this chapter names a tool, `06-tooling.md` owns its version and configuration; where it names a policy or an isolation mechanism, `04-security.md` owns its behaviour and this chapter owns only where the code lives and how it is wired.

Requirement prefixes: `ARCH` for the repository and cross-cutting structure, `API` for the backend and the contract, `WEB` for the frontend.

## 1. Principles

These four sentences explain most of the rules below. When a case is not covered, apply them.

1. **One obvious place for each piece of code.** Several people and agents build Tenure in parallel. A structure with one place per kind of code is one where two changes rarely touch the same file, and where a reviewer can tell from the path alone whether a file is where it belongs.
2. **Discovery instead of registration.** Shared lists that every module would edit (a list of endpoints, a list of entity sets, a list of error codes) are replaced by conventions the code discovers at start-up. A file that every module edits is a file every module collides in.
3. **The API is the authority.** Business rules and access decisions live in the API. The web app renders what the API returns, including flags that say which actions the current person may take; it never decides on its own what is allowed.
4. **Demo-grade proportion.** Tenure is a demonstration product that a small team must be able to read in an afternoon. No layer, library or option is added unless a requirement needs it. "One way to do it" beats "the most flexible way".

## 2. Repository

### 2.1 Folder tree

The tree below is complete down to the level at which an implementer knows where every kind of file goes. Every folder carries a one-line purpose. Files that a later section explains are marked with that section.

```
tenure/
├── AGENTS.md                      # rules for coding agents (text in 06-tooling.md)
├── CLAUDE.md                      # one line that imports AGENTS.md
├── README.md                      # what Tenure is, quick start, links (08-self-hosting.md)
├── LICENSE                        # MIT
├── CONTRIBUTING.md                # commands and commit rules for people
├── SECURITY.md                    # how to report a vulnerability
├── GLOSSARY.md                    # the one word for each domain concept
├── .editorconfig  .gitattributes  .gitignore  .dockerignore  .gitleaks.toml
├── .csharpierrc.json              # C# formatter settings (06-tooling.md)
├── .vscode/                       # recommended extensions and workspace settings (06-tooling.md)
├── .node-version                  # pins Node.js
├── global.json                    # pins the .NET SDK and the test runner
├── Tenure.slnx                    # the .NET solution (API project and test project)
├── Directory.Build.props          # build and analyzer settings for every .NET project
├── Directory.Packages.props       # every NuGet version, in one place
├── BannedSymbols.txt              # APIs that are compile errors (06-tooling.md)
├── .config/
│   └── dotnet-tools.json          # local .NET tools (formatter, EF command line)
├── package.json                   # root scripts only: dev, check, verify, gen:api, test:*
├── pnpm-workspace.yaml            # the workspace: apps/web (the only JavaScript package)
├── pnpm-lock.yaml
├── lefthook.yml                   # git hooks (06-tooling.md)
├── commitlint.config.mjs          # commit message rules (06-tooling.md)
├── .oxfmtrc.json                  # formatter settings for every non-C# file
├── compose.yaml                   # self-hosting: postgres, migrate, api, web (08-self-hosting.md)
├── compose.e2e.yaml               # override for the end-to-end run that enables the demo (07-testing.md)
├── compose.dev.yaml               # local development: postgres, test-db (port 5433) and a mail catcher
├── .env.example                   # every variable the Compose file reads, no working values
├── deploy/                        # database init script, backup and restore scripts (08-self-hosting.md)
├── contracts/
│   └── openapi.json               # the API contract; written by the API build, committed, never edited (§5)
├── scripts/                       # Node scripts behind the root commands (06-tooling.md)
├── docs/
│   ├── spec/                      # this specification: README.md and the numbered chapters
│   │   └── 02-rules/              # business rules, one file per module
│   ├── adr/                       # architecture decision records, NNNN-title.md
│   ├── development.md             # measured command times, local set-up notes
│   └── self-hosting.md            # the operator's guide (08-self-hosting.md)
├── apps/
│   ├── api/
│   │   ├── AGENTS.md              # API-specific rules for agents
│   │   ├── CLAUDE.md              # one line that imports the AGENTS.md beside it
│   │   ├── Dockerfile             # (08-self-hosting.md)
│   │   ├── src/Samples/           # built-in sample files for demo organizations, copied to the publish output (08, 09)
│   │   ├── src/Tenure.Api/        # the one API project (§3)
│   │   │   ├── Tenure.Api.csproj  packages.lock.json
│   │   │   ├── Program.cs         # composition root; nobody edits it after the foundation
│   │   │   ├── appsettings.json   # non-secret defaults only
│   │   │   ├── appsettings.Development.json
│   │   │   ├── Common/            # cross-cutting code with no business rules (§3.2)
│   │   │   └── Features/          # one folder per module (§3.3)
│   │   └── tests/Tenure.Api.Tests/
│   │       ├── Tenure.Api.Tests.csproj  packages.lock.json
│   │       ├── Support/           # ApiFactory (test host), TestOrganization builder, AuthedClient (07-testing.md)
│   │       ├── Architecture/      # model, endpoint, source and boundary tests
│   │       ├── Persistence/       # schema-level tests: migration applies, cascade, constraints
│   │       └── Features/<Module>/ # each module's unit and integration tests
│   └── web/
│       ├── AGENTS.md              # web-specific rules for agents
│       ├── CLAUDE.md              # one line that imports the AGENTS.md beside it
│       ├── Dockerfile             # (08-self-hosting.md)
│       ├── package.json
│       ├── next.config.ts         # typed routes, standalone output; reads no environment variable (§6.3)
│       ├── tsconfig.json
│       ├── .oxlintrc.json         # lint rules (06-tooling.md)
│       ├── orval.config.ts        # client generator settings (§5.6)
│       ├── vitest.config.ts  playwright.config.ts  knip.json  postcss.config.mjs
│       ├── tools/lint/            # small local lint plugins (06-tooling.md)
│       ├── e2e/                   # end-to-end journeys (07-testing.md)
│       └── src/
│           ├── proxy.ts           # CSP nonce for every page; sign-in redirect without the session cookie (WEB-16)
│           ├── app/               # routes only: pages, layouts, error and loading files (§6.1)
│           ├── features/<module>/ # everything specific to one module (§6.7)
│           ├── components/
│           │   ├── ui/            # primitives (button, input, dialog …)
│           │   ├── shared/        # composed building blocks every module uses
│           │   └── layout/        # the application shell
│           └── lib/
│               ├── api/           # fetcher, query client, problem handling
│               │   └── generated/ # client generator output; committed, never edited
│               ├── session/       # reading the session on the server, session context on the client
│               ├── env.ts         # the only reader of process.env
│               ├── routes.ts      # every path, the navigation and notification targets (§6.8)
│               ├── format.ts      # dates, money, numbers in the organization's settings
│               └── utils.ts       # cn() and other tiny helpers
```

| ID | Requirement |
|---|---|
| ARCH-01 | The repository is one pnpm workspace with exactly one JavaScript package (`apps/web`) and one .NET solution (`Tenure.slnx`) at the root. There is no task runner (no Turborepo, no Nx) and no `packages/` folder: with one JavaScript package there is no task graph to cache and no second consumer to share code with. |
| ARCH-02 | The .NET solution files (`Tenure.slnx`, `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `BannedSymbols.txt`) live at the repository root, so that `dotnet` and `pnpm` commands both run from the root and the build settings apply to every project by position. |
| ARCH-03 | The API is one production project, `apps/api/src/Tenure.Api`, and one test project, `apps/api/tests/Tenure.Api.Tests`. No Domain, Application or Infrastructure projects: a project boundary cuts across every module, so each module agent would write into three projects at once. The one boundary that matters (a module never calls another module's use cases) is enforced by an architecture test (API-07). |
| ARCH-04 | No new top-level folder, project, workspace package or layer is added without a new ADR in `docs/adr/`. |
| ARCH-05 | `contracts/openapi.json` is the only file in `contracts/`. It is produced by the API build (API-65) and read by the client generator (API-71). |
| ARCH-06 | Hosting-specific files for any particular server (deployment descriptors, host names, resource caps of one installation) are not kept in this repository. The repository carries only what any self-hoster uses: `compose.yaml`, the two Dockerfiles, `.env.example` and `deploy/` (the database init script and the backup and restore scripts); `08-self-hosting.md` specifies them. `compose.dev.yaml` and `compose.e2e.yaml` serve local development and the end-to-end run only. |
| ARCH-07 | Documentation lives under `docs/`: the specification in `docs/spec/`, decision records in `docs/adr/` (numbered `NNNN-short-title.md`, never renumbered), `docs/development.md` for measured command times and local set-up, and `docs/self-hosting.md` for operators. The glossary stays at the root as `GLOSSARY.md`. |

### 2.2 Module names

A module is one area of the product with its own rules chapter. Its name is identical in the API folder, the web folder, the commit scope and the OpenAPI tag, so that a person who knows one of them knows all four.

| Module (API folder) | Web folder | Commit scope and OpenAPI tag | Covers | Rules chapter |
|---|---|---|---|---|
| `Identity` | `identity` | `identity` | sign-in, sign-out, the session, the password-reset request and its completion, the invitation preview and accepting an invitation, changing one's own password, the `reset-link` console command | [`04-security.md`](04-security.md) |
| `Setup` | `setup` | `setup` | instance information, first-run setup and its code check, `IOrganizationFactory` (the one service that creates an organization with its first Admin) | [`08-self-hosting.md`](08-self-hosting.md) |
| `Organization` | `organization` | `organization` | organization settings, companies, departments, reporting line and org chart, About page with milestones and board members | [`02-rules/organization.md`](02-rules/organization.md) |
| `People` | `people` | `people` | the employee record, directory, profile, issuing invitations and reset links, lifecycle, suspend and restore access, account kind and compensation permission, employee import, comments on records | [`02-rules/people.md`](02-rules/people.md) |
| `Attendance` | `attendance` | `attendance` | check-in and check-out, days, attendance corrections, admin edits, shifts and assignments, holiday sets | [`02-rules/attendance.md`](02-rules/attendance.md), [`02-rules/shifts-and-holidays.md`](02-rules/shifts-and-holidays.md) |
| `Leave` | `leave` | `leave` | policies, balances, adjustments, requests with half days, approval, cancellation | [`02-rules/leave.md`](02-rules/leave.md) |
| `Compensation` | `compensation` | `compensation` | salary components, pay structures, the payslip preview, loan types and loans | [`02-rules/compensation-and-loans.md`](02-rules/compensation-and-loans.md) |
| `Expenses` | `expenses` | `expenses` | categories, requests with items, approval, marking paid, summary | [`02-rules/expenses.md`](02-rules/expenses.md) |
| `Assets` | `assets` | `assets` | categories, types, assets, assignment and return, history | [`02-rules/assets.md`](02-rules/assets.md) |
| `Documents` | `documents` | `documents` | employee document types and folders, employee documents, verification, expiry, organization documents | [`02-rules/documents.md`](02-rules/documents.md) |
| `Hiring` | `hiring` | `hiring` | candidates, candidate tasks and the feedback provider's feedback requests, job offers, "Hire" | [`02-rules/hiring.md`](02-rules/hiring.md) |
| `Exits` | `exits` | `exits` | resignations and terminations, approval, the last working day | [`02-rules/exits.md`](02-rules/exits.md) |
| `Announcements` | `announcements` | `announcements` | announcements, comments, likes, mentions | [`02-rules/announcements-and-praise.md`](02-rules/announcements-and-praise.md) |
| `Praise` | `praise` | `praise` | praise | [`02-rules/announcements-and-praise.md`](02-rules/announcements-and-praise.md) |
| `Notifications` | `notifications` | `notifications` | the notification list, unread count, mark as read | [`02-rules/notifications.md`](02-rules/notifications.md) |
| `Activity` | `activity` | `activity` | the read-only audit trail and the sign-in activity data | [`02-rules/dashboard-and-activity.md`](02-rules/dashboard-and-activity.md) |
| `Dashboard` | `dashboard` | `dashboard` | the Admin dashboard, the employee home, the My team area | [`02-rules/dashboard-and-activity.md`](02-rules/dashboard-and-activity.md) |
| `Demo` | `demo` | `demo` | provisioning and start-over, the demo bar and switching between the three demo people, expiry and cleanup, the sample-file list, the landing route, the development `seed` command | [`09-demo.md`](09-demo.md) |

| ID | Requirement |
|---|---|
| ARCH-08 | The module list above is complete. A new module needs an ADR and a rules chapter. Business units and company import do not exist in Tenure and get no folder. |
| ARCH-09 | The API folder name is PascalCase and every other form is the lower-case, kebab-case form of the same word (`Organization` / `organization`). The commit scopes of `06-tooling.md` are the web folder names plus the non-module scopes that chapter lists. |

## 3. Backend

### 3.1 Shape

| ID | Requirement |
|---|---|
| API-01 | The API is an ASP.NET Core application using Minimal APIs with typed results (`TypedResults`, `Results<…>`). There are no controllers, no mediator library, no repository classes and no object-mapping library. A use case is a static class with a `Map` method and a `Handle` method that uses the database context directly; mapping between entities and response records is an explicit `From` method or a LINQ projection. |
| API-02 | `Program.cs` is written once by the foundation and calls three things: the platform registration in `Common` (services), the platform pipeline in `Common` (middleware), and endpoint discovery (API-05). No module edits it. When it is started with an argument, it runs that console command instead of the web server, with only the services the command needs: no web-only option validation (`Tenure:PublicUrl`, storage, email, demo), no storage probe (`08-self-hosting.md` HOST-65) and no pending-migration check (HOST-43). It exits with code 0 on success or a non-zero code on failure. The arguments are exactly: `migrate` (applies pending migrations through `ConnectionStrings:Tenure`, which Compose points at the schema-owning role for the `migrate` service only; in `Common/Persistence/`), `reset-link --email <address>` (prints a one-time password-reset link, `08-self-hosting.md` HOST-59; in `Features/Identity/`), and `seed` (provisions a demo organization for local development through `IOrganizationFactory`; in `Features/Demo/`; refused with exit code 2 unless `ASPNETCORE_ENVIRONMENT=Development`). Each command is a class implementing `IConsoleCommand` (`Common/Hosting/`), found by its name; an unknown argument exits with code 2. A command's output goes through `ConsoleOutput` (`Common/Hosting/ConsoleOutput.cs`), never through the logger. The file ends with `public partial class Program;` so the test host can reference it. |
| API-03 | The API project targets .NET 11 with nullable reference types on and warnings as errors (`06-tooling.md` owns the full property list). |

### 3.2 `Common/`: the cross-cutting code

`Common/` holds code every module uses and that carries no business rule. It is written by the API platform package and afterwards changed only through the integrator ([`11-work-packages.md`](11-work-packages.md)).

| Folder | Purpose |
|---|---|
| `Common/Auth/` | ASP.NET Core Identity and cookie session setup; session validation (`04-security.md` SEC-10), which fills `TenantContext`, loads `CurrentUser` and refuses the session of an ended demo organization with `demo.expired`; `CurrentUser` (who is calling); `Policies` (the named authorization policies); `Access` (resource-level checks: self, manager of the person, may decide a request, not one's own record) with `AccessErrors.cs` (§3.5); the same-origin check for unsafe methods. Behaviour is specified in `04-security.md`. |
| `Common/Tenancy/` | `ITenantOwned`, `TenantContext` (the current organization, filled by session validation or entered explicitly), the save interceptor that stamps and guards `OrganizationId` (§3.6). |
| `Common/Persistence/` | `AppDbContext`, `ModelConventions` (naming, keys, enum storage, the tenant query filter, the status concurrency token of API-30), `AuditInterceptor`, `RequireAsync` and `RequireReferenceAsync` (§3.6), `RowLocks` (the row locks, the employee-number counter and setup's advisory lock; with the `migrate` command, the only hand-written SQL, API-34), paging, sorting and search helpers, the `migrate` command, `Migrations/` (§3.8). |
| `Common/Errors/` | `ErrorCode`, `CommonErrors` (the `common.*` codes), `DomainException`, `InvalidRequestException`, the one exception handler that writes ProblemDetails, the database-error translation (§3.5). |
| `Common/Hosting/` | `IConsoleCommand`, the dispatcher that runs a console command instead of the web server, and `ConsoleOutput`, the one writer to standard output (API-02). |
| `Common/Endpoints/` | `IEndpointGroup`, endpoint discovery, `MapApiGroup` (the `/api/v1` prefix, tag and common filters). |
| `Common/OpenApi/` | OpenAPI document settings: schema names, required members, enum strings, operation ids, the policy extension (§5.5). |
| `Common/Contracts/` | the interfaces through which one module calls another's behaviour (API-08). |
| `Common/Time/` | `OrgClock`: the organization's local date and time from `TimeProvider` and the organization's IANA time zone (§3.9). |
| `Common/Jobs/` | the hosted service that runs every `IDailyTask` (§3.10). |
| `Common/Files/` | `IFileStore` and its disk implementation (`08-self-hosting.md` HOST-60 to HOST-66); the upload helper every upload endpoint uses (content detection, size, the stored-file row, and in a demo organization the sample key instead of a body); the download endpoint `GET /api/v1/files/{id}` (`04-security.md` SEC-52). |
| `Common/Email/` | `IEmailSender`: SMTP when configured, otherwise nothing is sent and the caller shows a link to copy (`08-self-hosting.md` HOST-72); the in-process email queue and the hosted service that drains it (`04-security.md` SEC-23). |
| `Common/Notifications/` | `Notifier`, the implementation of `INotifier`: adds notification rows to the current unit of work. Other modules record notifications from the first day; the Notifications module owns only the read side. |
| `Common/Activity/` | `ActivityLog`, the implementation of `IActivityLog`: adds audit entries to the current unit of work. |
| `Common/Export/` | the CSV and Excel writers used by every export endpoint (the spreadsheet package is named in `06-tooling.md`). |
| `Common/RateLimiting/` | the rate-limiter policies for anonymous routes and demo provisioning (limits in `04-security.md` and `09-demo.md`). |
| `Common/Configuration/` | the options classes and their validation (§3.12). |
| `Common/Health/` | the liveness and readiness endpoints (§3.14). |

| ID | Requirement |
|---|---|
| API-04 | `Common/` contains no business rule: no leave arithmetic, no state transition, no decision about a specific module's data. A rule that two modules need belongs to the module that owns the data, exposed through an interface in `Common/Contracts/`. |

### 3.3 `Features/`: the anatomy of a module

Every module folder has the same anatomy. A module that does not need one of the optional files does not create it.

```
Features/<Module>/
├── Domain/                        # entities, enums, value records, <Entity>Configuration.cs
├── <Aggregate>/                   # optional sub-folder when a module has several aggregates, e.g. Departments/
│   ├── <VerbNoun>.cs              # one use case: request and response records, Map, Handle
│   └── <Noun>Response.cs          # a response record shared by several use cases of this aggregate
├── <Module>Endpoints.cs           # the route groups of the module; the only place its routes are composed
├── <Module>Rules.cs               # optional: pure calculations and checks
├── <Module>Errors.cs              # this module's error codes with their status
├── <Module>DailyTask.cs           # optional: this module's daily duty (IDailyTask)
└── <Module>DemoSeed.cs            # this module's part of the demo story (IDemoSeed)
```

| ID | Requirement |
|---|---|
| API-05 | Each module has exactly one `<Module>Endpoints.cs`, a `sealed` class implementing `IEndpointGroup`. Its `Map` method creates the module's route groups with `MapApiGroup` and calls each use case's `Map`. At start-up `Program.cs` finds every non-abstract `IEndpointGroup` in the assembly and calls it; there is no list of modules anywhere. |
| API-06 | One use case is one file named verb plus noun (`ApproveLeaveRequest.cs`) containing one `static` class of the same name. The class holds its nested `Request` and `Response` records (when they are not shared), a `public static RouteHandlerBuilder Map(RouteGroupBuilder group)` and an `internal static async Task<…> Handle(…)`. `Map` names the operation with `.WithName(nameof(<UseCase>))` and declares its policy (API-21). A use-case file stays under 300 lines; when it would not, its calculation moves to `<Module>Rules.cs`. |
| API-07 | A module may read any module's entities through `AppDbContext`. It may not reference another module's use-case classes, `<Module>Rules`, `<Module>Errors` or response records. An architecture test fails when a type in `Tenure.Api.Features.<A>` references a type in `Tenure.Api.Features.<B>` outside `Tenure.Api.Features.<B>.Domain`. Writing to another module's entities is allowed only through an interface in `Common/Contracts/` (API-08); the one exception is `IOrganizationFactory`, which creates a new organization's first rows (§3.4); the second is People's person-lifecycle code (add, cancel invitation, reactivate, and `IEmployeeDirectory`), which creates and deletes a person's shift assignments and pay-structure row directly (`02-rules/people.md` PPL-30, PPL-43, PPL-85; `02-rules/exits.md` EXIT-23), referencing only the other modules' `Domain` types. |
| API-08 | Behaviour that crosses modules goes through an interface in `Common/Contracts/`, implemented by the module that owns the data and registered by that module's `<Module>Endpoints` class in its `AddServices(IServiceCollection services)` method. `IEndpointGroup` declares `AddServices` with an empty default body and `Map`; discovery calls every group's `AddServices` while services are registered and its `Map` after the application is built. The interfaces at launch are listed in §3.4. A new interface is added by the integrator. |
| API-09 | Anything with arithmetic or branching on data (leave days, balances, a day's attendance status, the payslip preview, an expiry date) is a `public static` pure function in `<Module>Rules.cs`: it takes plain values (including the current date or instant as a parameter) and returns a value. It does not read the database or the clock. Each one is unit-tested with the worked examples of its rules chapter. |
| API-10 | State changes are methods on the entity (`request.Approve(actorEmployeeId, now)`). The method checks that the transition is allowed from the current state and throws `DomainException.StateChanged(Status)` (409 `common.state_changed`) when it is not, or the module's code for a module rule. A handler never assigns a status field directly. Rules about who may act (for example "nobody approves their own request") are enforced both by `Access` in the handler and inside the transition method, so that no handler can forget them. |
| API-11 | `Domain/` holds the module's entities, enums and their `IEntityTypeConfiguration<T>` classes, one configuration per entity, named `<Entity>Configuration.cs`, beside the entity. Entities are `sealed` classes with private setters, a private parameterless constructor for EF Core, and a public constructor or factory method that creates a valid instance. The columns, keys, indexes and constraints are defined by [`03-data-model.md`](03-data-model.md); after the schema package has landed, a module may add methods to its entities but may not change their mapped shape (ARCH-23). |
| API-12 | A module that has several aggregates (for example Organization: companies, departments, the About page) may group its use cases in one sub-folder per aggregate, named with the plural noun (`Departments/`). `Domain/`, `<Module>Endpoints.cs`, `<Module>Rules.cs`, `<Module>Errors.cs` and `<Module>DemoSeed.cs` stay at the module root. Sub-folders deeper than one level are not used. |

### 3.4 Cross-module interfaces

These are the only ways one module calls another's behaviour. Each is declared in `Common/Contracts/` by the API platform package with the signature below, so that the packages on both sides can be built in parallel; a module that consumes an interface before its owner has landed uses a fake in its tests.

| Interface | Implemented by | Used by | Signature (C#, abridged) |
|---|---|---|---|
| `IWorkCalendar` | Attendance | Leave, Dashboard, Demo | `Task<IReadOnlyList<WorkDay>> GetDaysAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken ct)` where `WorkDay(DateOnly Date, WorkDayKind Kind, Guid? HolidayId)` and `WorkDayKind` is `Working`, `Weekend` or `Holiday`, computed from the shift assigned on each date and the employee's holiday set. |
| `IEmployeeDirectory` | People | Hiring, Exits | `Task<CreatedEmployee> CreateEmployeeAsync(NewEmployee input, CancellationToken ct)` (returns the employee number and pending invitation for delivery through `DeliverInvitationAsync` after commit, and allocates the first shift as `02-rules/people.md` requires); `Task EnsureMayLeaveAsync(Guid employeeId, CancellationToken ct)` (locks the organization row and throws `people.last_admin` or `people.last_compensation_holder` when ending this person's employment would leave none, `03-data-model.md` DM-151; Exits calls it when a resignation is filed and again before approving an exit); and `Task EndEmploymentAsync(Guid employeeId, DateOnly lastWorkingDay, EmploymentEndReason reason, CancellationToken ct)` (it also deletes the shift changes dated after the last working day, EXIT-23). They add changes to the current unit of work; the caller saves. |
| `IWaitingSteps` | Attendance, Leave, Expenses, Compensation, Documents, Exits | People (suspend access, account kind, reporting manager, end employment); each owner's `<Module>DailyTask` | `Task TakeOrphanedStepsAsync(CancellationToken ct)`: finds this module's Waiting steps in the entered organization that have no eligible decider (`02-rules/cross-cutting.md` X-47) and takes those whose approval-time checks pass; a step whose check fails stays Waiting and the next daily run tries again. It adds changes to the current unit of work; the caller saves. |
| `IOrganizationFactory` | Setup | Setup's first-run endpoint; Demo (start, start-over, the `seed` command); `TestOrganization` (`07-testing.md`) | `Task<CreatedOrganization> CreateAsync(OrganizationProfile profile, NewOrganization input, CancellationToken ct)`. The `Minimal` profile creates, in this order: the organization (not a demo organization); its first company; the first Admin, an Active employee record (joining date = the organization's today, the first company, the first employee number) with an Admin account that holds the compensation permission; its pay structure with the defaults (basic salary 0.00, `BankTransfer`; `03-data-model.md` DM-70); the rows of every registered `IProvisioningStep` (at launch the default shift "Standard", assigned to the first Admin from the joining date); and one audit entry. It is what first-run setup (`08-self-hosting.md` HOST-56) and every integration test (`07-testing.md` TEST-14) start from. The `Demo` profile creates only the organization row (a demo organization, `input.DemoEndsAt` set), with the ids of the three demo people generated in advance and passed to every `IDemoSeed` in `DemoSeedContext`; the companies, people, accounts and shifts all come from the `IDemoSeed` classes (§3.11, `09-demo.md` §5), and no `IProvisioningStep` runs. The factory creates its own DI scope, enters the new organization there (§3.6 item 6) and saves everything in one transaction, so it also works inside a request that already carries an organization (demo start-over). It writes the organization, company, employee and account rows itself, because it runs before any module can; the module-boundary test (API-07) allows this for `Features/Setup/OrganizationFactory.cs` only. It is the one code path that creates an organization. `Task DeleteDemoAsync(Guid organizationId, CancellationToken ct)` deletes a demo organization and every row in it by cascade (a demo organization stores no files, `04-security.md` SEC-53); it refuses any organization that is not a demo organization. |
| `IProvisioningStep` | Attendance (the default shift) | `IOrganizationFactory` | `int Order { get; }` and `Task RunAsync(ProvisioningContext context, CancellationToken ct)`, where `context` carries the new organization's id, its first company and the first Admin's employee id. Attendance's step creates the shift "Standard" of `02-rules/shifts-and-holidays.md` and assigns it to the first Admin. Steps run for the `Minimal` profile only, inside the factory's transaction, and only add rows. A module that must exist in every new organization adds a step; nobody edits the factory. |
| `INotifier` | `Common/Notifications` | every module that notifies | `void Notify(Guid recipientEmployeeId, NotificationKind kind, NotificationTarget target)`; adds a row to the current unit of work. The kinds and their recipients are in `02-rules/notifications.md`. |
| `IActivityLog` | `Common/Activity` | every module that records history | `void Record(ActivityAction action, object entity, object? details = null)`; adds an audit entry to the current unit of work with the actor and time taken from the session and the clock, never from the request. What is recorded is in `02-rules/dashboard-and-activity.md`. |
| `IFileStore` | `Common/Files` | Documents, Expenses, People (picture), Organization (logo), Hiring (offer documents), Announcements (attachments) | The four operations of `08-self-hosting.md` HOST-60: `Task<string> SaveAsync(Stream content, CancellationToken ct)` stores under a new key `org/<organizationId>/<uuid>` of the entered organization and returns the key; `Task<Stream> OpenReadAsync(string key, CancellationToken ct)`; `Task DeleteAsync(string key, CancellationToken ct)`; `Task DeleteOrganizationAsync(Guid organizationId, CancellationToken ct)` removes every key of the organization (`03-data-model.md` DM-111). Keys never contain user-supplied names (HOST-61). Keys starting with `sample/` are read from the built-in sample folder and are never saved or deleted (HOST-66). Every stored file belongs to the record it was uploaded for: the upload and the record's reference to it are saved in one unit of work, and no file exists without an owner. |
| `IEmailSender` | `Common/Email` | Identity, People | `Task<bool> TrySendAsync(EmailMessage message, CancellationToken ct)` returns `false` when no SMTP is configured, the organization is a demo organization, or the send failed; the caller then answers `{ "delivery": "link", … }` (`08-self-hosting.md` HOST-72). `void Enqueue(EmailMessage message)` hands a message to the in-process queue, for the anonymous reset request whose response must not wait on mail (`04-security.md` SEC-23). |
| `IDailyTask` | any module | `Common/Jobs` | `Task RunAsync(Guid organizationId, DateOnly organizationToday, CancellationToken ct)` (§3.10). |
| `IDemoSeed` | each module | `IOrganizationFactory` (the `Demo` profile) | `int Order { get; }` and `Task SeedAsync(DemoSeedContext context, CancellationToken ct)` (§3.11). |

| ID | Requirement |
|---|---|
| API-13 | A state change, its audit entry and its notifications are saved in one `SaveChangesAsync` call, so that an approval never exists without its history entry and its notification, or the other way round. `INotifier` and `IActivityLog` therefore only add rows; they never save. |
| API-14 | A module calls another module's behaviour only through the interfaces of §3.4. Adding a method to one of them is a change to `Common/` and goes through the integrator. |

### 3.5 Errors

Every response that is not a success is `application/problem+json` (RFC 9457). Success responses are the bare resource or list, without an envelope.

**Body.** The standard members plus two extensions that every error carries, `code` and `traceId`:

```json
{
  "type": "about:blank",
  "title": "There is not enough leave balance for these dates.",
  "status": 422,
  "detail": "You are 1.5 days short from 14 May.",
  "code": "leave.insufficient_balance",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

Four codes add one more member: `common.validation_failed` and `common.invalid_reference` add `errors` (below); `common.conflict` adds `field`, the camelCase name of the field whose value is already taken (`02-rules/cross-cutting.md` X-44); `common.in_use` adds `references`, a list of `{ "entityType": "Loan", "count": 3 }` (X-32); `common.state_changed` adds `currentStatus`, the record's status as it now stands (X-43). Codes answered with 429 or 503 also send a `Retry-After` header.

A validation failure adds `errors`, an object whose keys are camelCase JSON paths of the request (`name`, `items[0].amount`) and whose values are arrays of messages:

```json
{
  "type": "about:blank",
  "title": "One or more fields are invalid.",
  "status": 400,
  "code": "common.validation_failed",
  "errors": { "name": ["The name is required."] },
  "traceId": "…"
}
```

**Status per kind of failure.**

| Kind of failure | Status | Raised by |
|---|---|---|
| The request's shape is invalid (missing field, too long, wrong format, unknown sort key, page size over 100), or the body cannot be read | 400 | built-in validation, `InvalidRequestException` from a helper, or the framework |
| Not signed in, the session is no longer valid, the demo organization has ended, or the email and password do not match | 401 | session validation and sign-in (`04-security.md` SEC-03, SEC-10) |
| Signed in, but a policy or `Access` refuses this person, or the action is not available here (a demo refusal, the setup code), or a record of this organization the person may not read (for example another team's leave request, `04-security.md` AUTHZ-08) | 403 | a policy, `Access`, a demo check, setup |
| The resource does not exist or belongs to another organization | 404 | the handler, after a filtered lookup, so that the response never reveals that another organization's record exists |
| The resource's current state forbids the request: already decided, a value already taken, still in use, a state rule of the module | 409 | `DomainException` with a 409 code, or the database-error translation (API-18) |
| The upload is larger than allowed | 413 | the request-size limit, before any handler runs |
| A well-formed request breaks a business rule (for example more days than the balance allows), or names an id that does not resolve | 422 | `DomainException` with a 422 code, or `RequireReferenceAsync` (§3.6) |
| Too many requests | 429 | the rate limiter (`04-security.md`, `09-demo.md`) |
| Anything else | 500 | the exception handler logs the exception; the body carries only `title`, `status`, `code` and `traceId` |
| The demo cannot take another provisioning now | 503 | demo provisioning (`09-demo.md`) |

**The catalogue.** This table is the complete list of error codes. Every other chapter cites these codes; the rules chapters write only the part after the dot (`in_use` is `common.in_use`, `last_admin` is `people.last_admin`, `02-rules/cross-cutting.md`). Modules not listed (Compensation, Expenses, Assets, Documents, Hiring, Announcements, Praise, Notifications, Activity, Dashboard) have no codes of their own at launch: their refusals use the `common` codes and the access codes.

| Code | Status | Meaning | Declared in |
|---|---|---|---|
| `common.validation_failed` | 400 | The request's shape is invalid; `errors` per field. | `Common/Errors/CommonErrors.cs` |
| `common.malformed_request` | 400 | The body is not valid JSON or cannot be bound. | same |
| `common.unauthenticated` | 401 | No session, or the session is no longer valid (`04-security.md` SEC-10). | same |
| `common.forbidden` | 403 | A policy or `Access` refuses the caller (`04-security.md` AUTHZ-04, AUTHZ-10). | same |
| `common.cross_site_request` | 403 | An unsafe request failed the same-origin check (`04-security.md`). | same |
| `common.not_found` | 404 | The route's resource is absent or in another organization (ISO-09, ISO-13). | same |
| `common.conflict` | 409 | A value that must be unique is taken; `field` names it (X-44). | same |
| `common.in_use` | 409 | A delete is refused while other records refer to the record; `references` counts them (X-32). | same |
| `common.state_changed` | 409 | The record's status no longer allows the action, usually because someone else decided first; `currentStatus` (X-43, API-30). | same |
| `common.payload_too_large` | 413 | The body or upload is over the size limit (`04-security.md`, `08-self-hosting.md` HOST-63). | same |
| `common.unsupported_media_type` | 415 | The request's content type is not accepted (API-60). | same |
| `common.invalid_reference` | 422 | An id in the body does not resolve in the organization; `errors` names the member (`04-security.md` ISO-13). | same |
| `common.file_type_not_allowed` | 422 | An upload's detected content type is not allowed (`04-security.md` SEC-54, HOST-63). | same |
| `common.export_too_large` | 422 | More than 10,000 rows match the export's filters (`02-rules/cross-cutting.md` X-51, `04-security.md` SEC-56). | same |
| `common.rate_limited` | 429 | A rate limit of `04-security.md` was reached. | same |
| `common.internal_error` | 500 | An unexpected failure; logged with the trace id. | same |
| `people.self_change` | 403 | The caller acts on their own record through an Admin or compensation action (`04-security.md` AUTHZ-14). | `Common/Auth/AccessErrors.cs` |
| `attendance.own_request`, `leave.own_request`, `expenses.own_request`, `compensation.own_request`, `exits.own_request`, `documents.own_request` | 403 | The caller tries to decide their own correction, leave request, expense request, loan, exit or document (`04-security.md` AUTHZ-10). | same |
| `identity.invalid_credentials` | 401 | Sign-in failed, for any reason a guesser could learn from (`04-security.md` SEC-03). | `Features/Identity/IdentityErrors.cs` |
| `identity.access_suspended` | 403 | The password is right but access is suspended (SEC-04). | same |
| `identity.employment_ended` | 403 | The password is right but employment has ended (SEC-04). | same |
| `identity.link_invalid` | 400 | An invitation or reset token is unknown, used, expired or for the wrong state (SEC-24). | same |
| `setup.invalid_code` | 403 | The setup code is wrong (`08-self-hosting.md` HOST-53). | `Features/Setup/SetupErrors.cs` |
| `organization.hierarchy_cycle` | 422 | A parent company would create a cycle (`02-rules/organization.md` ORG-11). | `Features/Organization/OrganizationErrors.cs` |
| `organization.last_company` | 422 | The last company cannot be deleted. | same |
| `organization.currency_in_use` | 409 | The currency cannot change while any amount exists. | same |
| `people.hierarchy_cycle` | 422 | A reporting manager would create a cycle (ORG-31). | `Features/People/PeopleErrors.cs` |
| `people.manager_ended` | 422 | The proposed reporting manager's employment has ended (ORG-32). | same |
| `people.has_history` | 409 | "Cancel invitation" on a person who already has records (`02-rules/people.md`). | same |
| `people.joining_date_after_records` | 422 | The new joining date is after existing records (PPL-06). | same |
| `people.records_after_end_date` | 422 | The end date is before existing check-ins. | same |
| `people.last_admin` | 409 | The change would leave no Admin who may sign in (`04-security.md` AUTHZ-15). | same |
| `people.last_compensation_holder` | 409 | The change would leave no holder of the compensation permission (AUTHZ-17). | same |
| `attendance.outside_employment` | 422 | The work date is outside the person's employment (`02-rules/attendance.md` ATT-02). | `Features/Attendance/AttendanceErrors.cs` |
| `attendance.no_shift` | 422 | No shift is in force on the work date. | same |
| `attendance.leave_day` | 409 | The date is approved full-day leave (ATT-70). | same |
| `attendance.already_checked_in` | 409 | The last punch of the work date is already a check-in. | same |
| `attendance.not_checked_in` | 409 | A check-out without an open check-in (ATT-03). | same |
| `attendance.invalid_sequence` | 422 | The punches would not alternate check-in and check-out. | same |
| `attendance.punch_outside_work_date` | 422 | A punch lies outside its work date. | same |
| `attendance.punch_in_future` | 422 | A punch lies in the future. | same |
| `attendance.correction_conflict` | 409 | A correction can no longer be applied as filed. | same |
| `leave.outside_employment` | 422, or 409 at approval | A requested day is outside the person's employment. | `Features/Leave/LeaveErrors.cs` |
| `leave.outside_leave_years` | 422 | The dates are outside the current and next leave year. | same |
| `leave.outside_policy_validity` | 422 | A date is outside the policy's validity. | same |
| `leave.not_in_policy` | 422 | The person is not in the policy's scope. | same |
| `leave.no_working_days` | 422 | The range contains no working day (LEAVE-43). | same |
| `leave.insufficient_balance` | 422, or 409 at approval | The balance does not cover the request. | same |
| `leave.days_have_attendance` | 422, or 409 at approval | A requested day already has check-ins. | same |
| `leave.leave_overlap` | 409 | A requested half day is already held by a live request. | same |
| `leave.policy_in_use` | 409 | The policy's type cannot change once it has requests or adjustments. | same |
| `exits.last_day_passed` | 422 | The last working day has passed while the request waited (`02-rules/exits.md` EXIT-11). | `Features/Exits/ExitsErrors.cs` |
| `demo.expired` | 401 | The session's demo organization has passed its expiry, or has already been deleted (`09-demo.md` DEMO-26, `04-security.md` SEC-10, SEC-42). | `Features/Demo/DemoErrors.cs` |
| `demo.only` | 403 | A demo endpoint was called outside a demo organization. | same |
| `demo.person_protected` | 403 | The action targets one of the three demo people (DEMO-22). | same |
| `demo.feature_disabled` | 403 | A password feature in a demo organization: completing an invitation or reset, changing one's password (`04-security.md` SEC-40, SEC-41). | same |
| `demo.uploads_disabled` | 403 | A file body was sent in a demo organization; a sample key is expected (DEMO-43). | same |
| `demo.change_budget_used` | 403 | The demo organization has used its changes (DEMO-54). | same |
| `demo.people_limit` | 422 | The demo organization would exceed its people limit (DEMO-55). | same |
| `demo.address_limit` | 429 | Too many demos started from this address (DEMO-50). | same |
| `demo.rate_limited` | 429 | Too many writes per minute in this demo organization (DEMO-53). | same |
| `demo.busy` | 503 | Too many provisionings at once (DEMO-52). | same |
| `demo.capacity_reached` | 503 | The live-demo cap is reached (DEMO-51). | same |

| ID | Requirement |
|---|---|
| API-15 | A broken business rule leaves a handler or an entity method only as `throw new DomainException(<Module>Errors.<Name>)`, optionally with a `detail` string for the person, or through one of the three helpers that fill the extra member of §3.5: `DomainException.Taken("name")` (`common.conflict` with `field`), `DomainException.InUse(references)` (`common.in_use` with `references`) and `DomainException.StateChanged(currentStatus)` (`common.state_changed`). One `IExceptionHandler` in `Common/Errors/` turns it into ProblemDetails with the status stored on the error code. Handlers contain no `try`/`catch` for expected failures. Pure functions in `<Module>Rules.cs` return values (for example a result record with a reason) and the caller decides whether to throw. |
| API-16 | Every code is `<prefix>.<reason>`, both parts snake_case. The prefix is `common` for the platform codes in `Common/Errors/CommonErrors.cs`; the module's name in lower case (§2.2) for the codes in that module's `<Module>Errors.cs`; and, for the access checks in `Common/Auth/AccessErrors.cs`, the module whose record is concerned. An `ErrorCode` carries its HTTP status: it is a `public static readonly ErrorCode` field created with `ErrorCode.Create(code, status, title)` or the shorthands `ErrorCode.Conflict(code, title)` (409) and `ErrorCode.Rule(code, title)` (422). No handler chooses a status; it is fixed beside the code. 401 is used only by sign-in and session validation (`04-security.md` SEC-03, SEC-10), 400 only by the codes the catalogue gives it, and 500 only by `common.internal_error`. A rule that is checked when a request is filed and checked again when it is decided has two fields with one code, 422 for the first and 409 for the re-check (the catalogue marks them); no other code has two statuses. An architecture test fails when a code's prefix does not match the file that declares it, when one code is declared twice with the same status, or when a status is outside 400, 401, 403, 404, 409, 413, 415, 422, 429, 500 and 503. |
| API-17 | The catalogue above is complete, and every code in it is declared in the file it names. A code is added by the integrator (WP-101), in the same change as its field and its row here; a chapter that needs a new refusal cites a catalogue code or asks for one. Every ProblemDetails response carries a `code`: the platform fills it from the status for responses the framework produces (an empty 404 becomes `common.not_found`, an empty 401 `common.unauthenticated`, an empty 403 `common.forbidden`), through `AddProblemDetails` customization and status-code pages. The contract documents every failure status an operation can answer as a problem-details body, including the platform ones (400, 401, 403, 413, 415, 429, 500, which `Common/OpenApi/ProblemResponses.cs` adds from the endpoint's shape), and a handler declares with `.ProducesProblem(...)` each status it raises by throwing. |
| API-18 | Database errors are translated in one place: a unique-index violation becomes 409 `common.conflict`, with `field` taken from the EF Core model: the index whose database name is the violated constraint, its last property in camelCase (`NormalizedEmail` gives `email`); a filtered index on a state (`_open`, `_waiting`, `_active`, `_single`, `_upload`) gives no `field`; a foreign-key violation on delete becomes 409 `common.in_use` with an empty `references`; a concurrency failure (API-30) becomes 409 `common.state_changed` with `currentStatus` read back from the database. These are backstops: a handler checks the expected cases first and throws with the details the person needs (for example `DomainException.InUse` with the counts of `02-rules/cross-cutting.md` X-32). |
| API-19 | A 500 response never contains an exception message, a stack trace, SQL or a configuration value. The exception is logged with the trace id, which is also returned, so a report from a person can be matched to the log line. |
| API-20 | Validation error keys are camelCase JSON paths that match the generated TypeScript request types, so the web app can place each message on its form field without translation. An integration test posts an invalid nested request and asserts the keys. |

### 3.6 Organization isolation: how it is wired

`04-security.md` specifies isolation between organizations and the tests that guard it. This section says where each piece lives and how the pieces connect, so the platform package can build them and every module can rely on them.

1. **The session carries the organization.** At sign-in, the session cookie receives the user's organization id as a claim (`04-security.md` names the claim).
2. **`TenantContext`** (`Common/Tenancy/TenantContext.cs`) is a scoped service with a read-only `Guid? OrganizationId`. For a signed-in request it is filled by session validation (`04-security.md` SEC-10), in the cookie handler's validation event, before any endpoint code runs; there is no middleware of its own. An unauthenticated request leaves it empty.
3. **The query filter.** `AppDbContext` takes `TenantContext` in its constructor and exposes `CurrentOrganizationId` (the context's value, or `Guid.Empty` when empty). `ModelConventions` walks the model and, for every entity type that implements `ITenantOwned`, applies one named query filter `"tenant"`: `e => e.OrganizationId == CurrentOrganizationId`. EF Core evaluates the context member per query, so each request sees only its own organization, and an empty context sees nothing. No entity configuration writes a filter by hand.
4. **The save interceptor.** `TenantSaveChangesInterceptor` runs before every save. For each added `ITenantOwned` entry it sets `OrganizationId` to the current organization when it is empty, and throws when it is set to another organization. For each modified or deleted `ITenantOwned` entry it throws when the original `OrganizationId` is not the current one. It throws when any `ITenantOwned` entry is saved while the context is empty.
5. **Ids that arrive in a request** are resolved through the filtered context before they are used (`04-security.md` ISO-12, ISO-13), with two helpers in `Common/Persistence/`. `db.RequireAsync<T>(id, ct)` resolves an id in the route; when it does not resolve, the response is 404 `common.not_found`. `db.RequireReferenceAsync<T>(id, field, ct)`, and its list form `db.RequireReferencesAsync<T>(ids, field, ct)`, resolve ids in the body; when one does not resolve, the response is 422 `common.invalid_reference` with `field` in `errors`, and nothing is written. An id from another organization is therefore never stored.
6. **Code that runs for an organization without a signed-in request**, or for an organization it has just created, sets the organization explicitly with `TenantContext.Enter(organizationId)`, which returns a scope object and works only once per DI scope. The callers form a closed list, the same as `04-security.md` ISO-05, checked by the source test of ISO-17: session validation (SEC-10); `IOrganizationFactory` (first-run setup, demo start and start-over, the `seed` command, `TestOrganization` of `07-testing.md`), which always works in a DI scope of its own; the demo cleanup service; the daily-task host; the email sender for each queued email (SEC-23); the `reset-link` command after its lookup; the anonymous identity handlers after their allow-listed lookup (sign-in SEC-02, the reset-request consumer SEC-23, token completion SEC-24, the invitation preview SEC-87); and `TestOrganization`'s builders, which write into the test's organization. Each enters exactly the organization of the row its lookup returned, or that it has just created, once, before any write; no caller takes an organization id from the request. The anonymous identity handlers' tenant context is always empty on entry, because SEC-10 does not validate a cookie on those endpoints. The list of files allowed to call `IgnoreQueryFilters` is closed the same way (ISO-11).
7. **Tables that are not organization-owned** (the organization itself, Identity's own tables if `04-security.md` keeps any outside the organization, data-protection keys) are on a short allow-list in the model test. Everything else implements `ITenantOwned`.

| ID | Requirement |
|---|---|
| API-21 | No route, query-string parameter or request record carries an organization id. Handlers never read the organization from anywhere except `TenantContext` (and normally never read it at all, because the filter and the interceptor apply it). |
| API-22 | Session validation's tenant step, `TenantContext`, the query filter convention, the save interceptor, `RequireAsync` and `RequireReferenceAsync` are written once in `Common/` by the platform package and are not re-implemented or bypassed in a module. A module that believes it needs a bypass stops and asks. |

### 3.7 Authorization: how it is wired

`04-security.md` defines the policies that implement the access words (anyone signed in, self, manager of the person, Admin, compensation permission), how each is evaluated, and the permission matrix. Here is where they live and how a use case uses them.

| ID | Requirement |
|---|---|
| API-23 | The fallback authorization policy denies every request. Each use case's `Map` calls `.RequireAuthorization(Policies.<Name>)` or `.AllowAnonymous()`; a group may set a policy for all its endpoints, and an endpoint may only narrow it. `Policies` (in `Common/Auth/Policies.cs`) holds the complete set of policy names; a module never registers its own. An architecture test fails when an endpoint has neither a named policy nor `AllowAnonymous`. |
| API-24 | Resource-level checks ("is this my record", "do I manage this person", "may I decide this request") go through the `Access` service in `Common/Auth/`. Handlers never compare account kinds or roles inline. A list handler that shows different rows to different people applies `Access`'s scope as a query predicate, so that it never loads rows it then hides. |
| API-25 | Where the web app must know whether to show an action on a record, the response carries a `can` object of booleans computed by the API with `Access` (`"can": { "approve": true, "cancel": false }`). Area-level facts (is the person an Admin, a manager, a holder of the compensation permission, in a demo organization) come from the session endpoint (API-75). The web app has no permission logic of its own. |
| API-26 | Each operation in the OpenAPI document carries an `x-tenure-policy` extension naming its policy, or `anonymous` (§5.5). Because the document is committed, every change to who may call an endpoint shows up as a diff in review. |

### 3.8 Persistence and migrations

The data model itself (every table, column and constraint) is in [`03-data-model.md`](03-data-model.md). This section fixes how the code expresses it.

| ID | Requirement |
|---|---|
| API-27 | The database is PostgreSQL 18 through Npgsql and EF Core. `AppDbContext` (`Common/Persistence/`) exposes no `DbSet` property for business entities; code uses `db.Set<T>()`. Entity configurations are found by `ApplyConfigurationsFromAssembly`. The only `DbSet` property is the one the data-protection key store requires. This is what lets every module add entities without editing the context. |
| API-28 | `ModelConventions` applies, for the whole model: snake_case names for tables, columns, keys and indexes (through the naming-conventions package named in `06-tooling.md`); UUID version 7 keys created in the application (`Guid.CreateVersion7()` in the entity constructor); every enum stored as its string name; `DateOnly` as `date`, `TimeOnly` as `time`, `DateTimeOffset` as `timestamptz` holding UTC; `decimal` as `numeric(14,2)` unless the entity's configuration states another precision; the `"tenant"` query filter (§3.6); a foreign key from `organization_id` to `organizations` with `ON DELETE CASCADE` on every `ITenantOwned` table; `NoAction` (`ON DELETE NO ACTION`, `03-data-model.md` DM-10) as the delete behaviour between business entities unless `03-data-model.md` says otherwise. An entity configuration states only what differs from these conventions (lengths, indexes, check constraints, specific relations). |
| API-29 | Audit columns (`created_at`, `created_by`, `updated_at`, `updated_by`), on the tables `03-data-model.md` gives them, are properties of an `IAudited` interface and are set by `AuditInterceptor` from `TimeProvider` and `CurrentUser`. Handlers never set them. `IAudited` declares the four properties read-only; `AuditInterceptor` sets them through the change tracker (`entry.Property(…).CurrentValue`), so entities keep private setters (API-11). Actor columns have no foreign key, so that history survives the removal of a never-activated person. |
| API-30 | Every decision is a conditional update on the expected status (`02-rules/cross-cutting.md` X-43), with no row-version column (`03-data-model.md` DM-26). For every entity that implements `IHasStatus` (it has a `Status` property), a convention in `ModelConventions` marks `Status` as a concurrency token, so EF Core writes `UPDATE … WHERE id = @id AND status = @loadedStatus`. Of two simultaneous decisions on one record, the second changes no row, its save fails, and the request answers 409 `common.state_changed` with the current status (API-18). No handler writes the condition itself, and no bulk update is used (`04-security.md` ISO-10). The other columns stay last-write-wins (X-44). |
| API-31 | Reads that return data project straight into response records with `Select` and use `AsNoTracking`; they do not load entities to map them in memory. Writes load the tracked entity, call its method, and save. |
| API-32 | There is one migration, `Initial`, in `Common/Persistence/Migrations/`, created by the schema work package from the complete model. Until the first tagged release, only the integrator changes the schema, by regenerating `Initial` (delete it and the model snapshot, run `dotnet ef migrations add Initial`). From the first tagged release on, a schema change is a new migration created by the integrator only; `Initial` is never edited again. Module packages never create, edit or delete a migration. |
| API-33 | The full check (`pnpm verify`, `06-tooling.md`) runs EF Core's pending-model-changes check, so a change to an entity's mapped shape that did not come with a regenerated migration fails before it can be merged. This makes ARCH-23 mechanical. |
| API-34 | Raw SQL is not used in modules. The API's hand-written SQL is in two files: `Common/Persistence/RowLocks.cs` (the row locks and the employee-number counter of `03-data-model.md` DM-151 to DM-153, DM-157 and DM-161, and the candidate row for "Hire" (`02-rules/hiring.md` HIRE-44), parameterized, each statement filtered on the entered organization, `04-security.md` ISO-15; and first-run setup's advisory lock with a fixed key, SEC-33) and `Common/Persistence/MigrateCommand.cs` (the privilege statement of `08-self-hosting.md` HOST-47). Everything else, collations included, is declared in the model and reaches the database through the generated migration. |
| API-35 | Text search on lists goes through one query extension, `query.WhereSearch(q, x => x.Name, …)` in `Common/Persistence/`, which does nothing for an empty `q` and otherwise matches any of the given columns with `EF.Functions.ILike` and a pattern built by `SearchPattern.Contains(q)`. The pattern escapes `%`, `_` and `\` in the person's input, so that a search for `50%` finds "50%" and not everything. Because PostgreSQL does not apply `ILIKE` to a non-deterministic collation, the extension compares each column under the default collation (`EF.Functions.Collate(column, "default")`), so it also works on the case-insensitive name columns of `03-data-model.md` DM-25. |

### 3.9 The clock

| ID | Requirement |
|---|---|
| API-36 | Code reads the current instant only through the injected `TimeProvider` (registered as `TimeProvider.System`; tests use `FakeTimeProvider`). `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now` and `DateTimeOffset.UtcNow` are banned symbols (`06-tooling.md`). |
| API-37 | Instants are `DateTimeOffset` in UTC. Calendar dates are `DateOnly`; times of day are `TimeOnly`. The organization's "today" and any conversion between an instant and a local date or time go through `OrgClock` (`Common/Time/OrgClock.cs`), which reads the organization's IANA time zone from its settings once per request. The rules for dates and time zones are in `02-rules/cross-cutting.md`. |

### 3.10 Background work

| ID | Requirement |
|---|---|
| API-38 | Background work runs in hosted services inside the API process on a `PeriodicTimer`; there is no job library and no separate worker. There are three: the demo cleanup service, owned by the Demo module (interval and behaviour in `09-demo.md`); the daily-task host in `Common/Jobs/`; and the email queue of `04-security.md` SEC-23 in `Common/Email/`. |
| API-39 | The daily-task host wakes every 15 minutes. For each organization it computes that organization's local date with `OrgClock`, opens a DI scope, enters the organization with `TenantContext.Enter`, and runs every registered `IDailyTask` once per organization and local date; it keeps the last date run per task and organization in memory; after a restart the day's tasks may run again, which API-40's idempotence makes harmless, and a missed day is caught up on the next tick. A failure in one task or one organization is logged and does not stop the others. A module adds a daily duty by adding a class that implements `IDailyTask` and registering it in its `AddServices`; nobody edits the host. |
| API-40 | Tasks are idempotent: running one twice for the same organization and date changes nothing the second time. The deployment runs one API instance; running several instances is out of scope, so the host takes no distributed lock. |

### 3.11 Demo seed contributions

| ID | Requirement |
|---|---|
| API-41 | Each module that has data in the demo story implements `IDemoSeed` in `Features/<Module>/<Module>DemoSeed.cs`. `Order` decides the sequence (structure before people, people before their records); the Demo module documents the order values in `Features/Demo/DemoSeedOrder.cs`, and `IOrganizationFactory` runs the seeds in that order in its one transaction (the `Demo` profile, §3.4). A seed reads what earlier seeds created through `DemoSeedContext` (for example the three demo people and the departments by key) and computes every date from `context.Today`. The story, counts and names are in [`09-demo.md`](09-demo.md); the module package writes its seed to match it. |

### 3.12 Validation of requests

| ID | Requirement |
|---|---|
| API-42 | Request shape is validated by the framework's built-in Minimal API validation (`AddValidation`) with data-annotation attributes on request record properties and `IValidatableObject` for checks that span several fields of one request. There is no validation library. A request that fails returns 400 before the handler runs. |
| API-43 | Request records use `init` properties with attributes (not positional parameters), so the attributes apply to the property that is serialized. Every string property has a maximum length; every collection has a maximum count; numbers that have a range state it. A required string uses `[Required]`, which also rejects a string of only spaces. |
| API-44 | Business rules are not data annotations. "The name is required" is an annotation; "the name is already used" and "the balance is too low" are `DomainException`s thrown by the handler or the entity. |
| API-45 | Free text is cleaned as `02-rules/cross-cutting.md` X-80 says, by the one shared text helper in `Common/`, in the request record, so validation sees the cleaned value. Text is stored as entered and rendered as plain text by the web app; the API does not strip or encode markup (`04-security.md`). |

### 3.13 Configuration

| ID | Requirement |
|---|---|
| API-46 | Configuration is read only through options classes in `Common/Configuration/`, one per section, bound with `AddOptions<T>().BindConfiguration("Tenure:<Section>").ValidateDataAnnotations().ValidateOnStart()`, so that a missing or invalid value stops the API at start with a message naming the setting. No code reads `IConfiguration` or environment variables directly outside this folder. To meet `08-self-hosting.md` CFG-03, `Program.cs` replaces the default environment-variables configuration source with `Common/Configuration/NonEmptyEnvironmentVariables.cs`, which loads environment variables the same way and drops every entry whose value is empty or whitespace, so an empty Compose variable leaves the option's default. |
| API-47 | The database connection is the connection string `ConnectionStrings:Tenure`. Everything else is under `Tenure:`: the single value `Tenure:PublicUrl` and the sections `Tenure:Setup`, `Tenure:Demo`, `Tenure:Email`, `Tenure:Storage`, `Tenure:ApiReference` and `Tenure:Http`. Environment variables use the .NET form (`ConnectionStrings__Tenure`, `Tenure__Storage__Path`). Every key, its default and which service reads it is in the variables table of [`08-self-hosting.md`](08-self-hosting.md); a new setting is added there and here together. |
| API-48 | `appsettings.json` and `appsettings.Development.json` hold only non-secret defaults (the development storage folder `./.data/files`); neither holds a connection string. `pnpm dev` passes the development connection to the API process as the environment variable `ConnectionStrings__Tenure`. The development database of `compose.dev.yaml` listens on `127.0.0.1` only and uses `POSTGRES_HOST_AUTH_METHOD=trust`, so that connection has no password. No configuration value is ever written to the log. |

### 3.14 Logging and health

| ID | Requirement |
|---|---|
| API-49 | Logging uses the built-in `Microsoft.Extensions.Logging` with the JSON console formatter outside development and the simple console formatter in development. There is no third-party logging library and no third-party telemetry. Each request's log scope carries the trace id, and the organization id and user id once known. Request and response bodies, cookies, tokens, passwords and configuration values are never logged. |
| API-50 | The API exposes `GET /health/live` (answers 200 while the process runs; touches nothing) and `GET /health/ready` (200 when the database answers, 503 otherwise). Both are anonymous, return no detail beyond the status, are outside `/api/v1` so the web app's forwarding route handler never forwards them, and are excluded from the OpenAPI document. The web app exposes `GET /health` as a static route handler (`app/health/route.ts`). |

### 3.15 Start-up order of the pipeline

For reference by the platform package; the details of each step are owned by the chapter in brackets.

1. The client address (`04-security.md` SEC-61, `08-self-hosting.md` HOST-96): forwarded-headers handling runs only when a client-address header is configured, and reads only that header.
2. The exception handler and status-code pages (§3.5).
3. Security headers (`04-security.md`).
4. Authentication: session validation (`04-security.md` SEC-10) fills `TenantContext` (§3.6) and refuses an ended demo organization's session with 401 `demo.expired`, except on the endpoints SEC-10 lists, where an ended demo cookie is treated as absent, and on the anonymous identity endpoints, where no cookie is validated.
5. The rate limiter (`04-security.md`).
6. Authorization.
7. Health endpoints, the OpenAPI document and the interactive reference when enabled (§5.5), and the discovered endpoint groups.

## 4. Worked example: the Departments slice on the API

This is the reference slice. It is built first, by its own work package, and every module copies its shape: the file names, the order of members in a file, the way a policy, an error and a test are written. The rules it implements are in [`02-rules/organization.md`](02-rules/organization.md); the columns are in [`03-data-model.md`](03-data-model.md). If a detail below differs from those chapters, those chapters win for the rule or the column, and this example still decides the shape of the code.

Behaviour shown by the example:

| Operation | Route | Policy | Success | Failures |
|---|---|---|---|---|
| List departments | `GET /api/v1/departments?page&pageSize&sort&q` | anyone signed in | 200, paged list with each department's people count | 400 bad paging or sort |
| Department options for a select | `GET /api/v1/departments/options` | anyone signed in | 200, `[{ id, name }]` | — |
| Get one | `GET /api/v1/departments/{id}` | anyone signed in | 200 | 404 |
| Create | `POST /api/v1/departments` | Admin | 201 with `Location` | 400, 403, 409 `common.conflict` (`field: "name"`) |
| Update | `PUT /api/v1/departments/{id}` | Admin | 200 | 400, 403, 404, 409 `common.conflict` (`field: "name"`) |
| Delete | `DELETE /api/v1/departments/{id}` | Admin | 204 | 403, 404, 409 `common.in_use` with `references` (`02-rules/organization.md` ORG-23) |

Files:

```
apps/api/src/Tenure.Api/Features/Organization/
├── Domain/Department.cs
├── Domain/DepartmentConfiguration.cs
├── Departments/ListDepartments.cs
├── Departments/ListDepartmentOptions.cs
├── Departments/GetDepartment.cs
├── Departments/CreateDepartment.cs
├── Departments/UpdateDepartment.cs
├── Departments/DeleteDepartment.cs
├── Departments/DepartmentResponse.cs
├── OrganizationEndpoints.cs
├── OrganizationErrors.cs
└── OrganizationDemoSeed.cs
apps/api/tests/Tenure.Api.Tests/Features/Organization/DepartmentsEndpointsTests.cs
apps/api/tests/Tenure.Api.Tests/Features/Organization/ListDepartmentsTests.cs
apps/api/tests/Tenure.Api.Tests/Features/Organization/DeleteDepartmentTests.cs
apps/api/tests/Tenure.Api.Tests/Features/Organization/DepartmentBuilders.cs
```

**Entity** (`Domain/Department.cs`). The entity guards its own invariants; the handler never sets a field directly.

```csharp
namespace Tenure.Api.Features.Organization.Domain;

public sealed class Department : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    private Department() { } // for EF Core

    public Department(string name, string? description)
    {
        Id = Guid.CreateVersion7();
        Change(name, description);
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }    // IAudited: set by AuditInterceptor (API-29)
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public void Change(string name, string? description)
    {
        Name = name;
        Description = description ?? "";
    }
}
```

**Configuration** (`Domain/DepartmentConfiguration.cs`). Only what differs from the conventions: the table name, key type, snake_case columns, the organization foreign key with its cascade, and the tenant filter all come from `ModelConventions`, which also declares the `case_insensitive` collation once for the model (`03-data-model.md` DM-25).

```csharp
namespace Tenure.Api.Features.Organization.Domain;

internal sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.Property(d => d.Name).HasMaxLength(Department.NameMaxLength).UseCollation("case_insensitive");
        builder.Property(d => d.Description).HasMaxLength(Department.DescriptionMaxLength);
        builder.HasIndex(d => new { d.OrganizationId, d.Name }).IsUnique(); // ux_departments_organization_id_name
    }
}
```

**Shared response** (`Departments/DepartmentResponse.cs`). Mapping is an explicit method, not a library.

```csharp
namespace Tenure.Api.Features.Organization.Departments;

public sealed record DepartmentResponse(Guid Id, string Name, string Description)
{
    public static DepartmentResponse From(Department d) => new(d.Id, d.Name, d.Description);
}
```

**List** (`Departments/ListDepartments.cs`). The shape of every paged list in the API.

```csharp
namespace Tenure.Api.Features.Organization.Departments;

public static class ListDepartments
{
    public sealed record Item(Guid Id, string Name, string Description, int PeopleCount);

    private static readonly SortKeys<Department> Sorts = new("name")   // default sort key
    {
        ["name"] = d => d.Name,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle)
            .WithName(nameof(ListDepartments))
            .WithDescription("`q` searches the department name.")   // API-59
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging, AppDbContext db, OrgClock clock, CancellationToken ct)
    {
        var today = clock.Today;                       // the organization's local date (§3.9)

        var page = await db.Set<Department>().AsNoTracking()
            .WhereSearch(paging.Q, d => d.Name)        // API-35; no-op when q is empty
            .SortBy(paging.Sort, Sorts)                // unknown key: InvalidRequestException → 400
            .Select(d => new Item(
                d.Id,
                d.Name,
                d.Description,
                db.Set<Employee>().Count(e =>
                    e.DepartmentId == d.Id && (e.EndDate == null || e.EndDate >= today))))
            .ToPagedResponseAsync(paging, ct);

        return TypedResults.Ok(page);
    }
}
```

**Create** (`Departments/CreateDepartment.cs`). The shape of every write.

```csharp
namespace Tenure.Api.Features.Organization.Departments;

public static class CreateDepartment
{
    // Every text is cleaned as it is bound, so validation sees the cleaned value (X-80).
    public sealed record Request
    {
        [Required, StringLength(Department.NameMaxLength)]
        public required string Name { get; init => field = TextInput.Clean(value); }

        [StringLength(Department.DescriptionMaxLength)]
        public string? Description { get; init => field = TextInput.Clean(value); }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("", Handle)
            .WithName(nameof(CreateDepartment))
            .ProducesProblem(StatusCodes.Status409Conflict)   // raised by throwing (API-17)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<DepartmentResponse>> Handle(
        Request request, AppDbContext db, IActivityLog activity, CancellationToken ct)
    {
        var name = request.Name;

        // The column's collation makes this comparison case-insensitive, like the unique index.
        if (await db.Set<Department>().AnyAsync(d => d.Name == name, ct))
        {
            throw DomainException.Taken("name");        // 409 common.conflict, field "name"
        }

        var department = new Department(name, request.Description);
        db.Add(department);
        activity.Record(ActivityAction.Created, department);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/api/v1/departments/{department.Id}", DepartmentResponse.From(department));
    }
}
```

`GetDepartment` returns `Results<Ok<DepartmentResponse>, NotFound>` from a filtered, projected lookup; a department of another organization is simply not found. `UpdateDepartment` has the same request record as `CreateDepartment`, declares 404 and 409 with `.ProducesProblem`, loads the tracked entity with `db.RequireAsync<Department>(id, ct)` (404 when absent, §3.6), checks the name against the other departments (`d.Id != id`, then `DomainException.Taken("name")`), calls `Change`, records the activity with an `ActivityDetails` listing one `FieldChange` per changed field, and saves. `ListDepartmentOptions` returns every department as `{ id, name }` ordered by name, unpaged (API-59).

**Delete** (`Departments/DeleteDepartment.cs`). The shape of every "really deleted, refused when in use" record.

```csharp
public static class DeleteDepartment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteDepartment))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id, AppDbContext db, IActivityLog activity, CancellationToken ct)
    {
        var department = await db.RequireAsync<Department>(id, ct);   // 404 common.not_found

        var references = EntityReferences.Of(
            ("Employee", await db.Set<Employee>().CountAsync(e => e.DepartmentId == id, ct)),
            ("Candidate", await db.Set<Candidate>().CountAsync(c => c.DepartmentId == id, ct)),
            ("JobOffer", await db.Set<JobOffer>().CountAsync(o => o.DepartmentId == id, ct)),
            ("LeavePolicy", await db.Set<LeavePolicy>().CountAsync(
                p => p.AudienceScope == AudienceScope.Department && p.AudienceIds.Contains(id), ct)),
            ("Announcement", await db.Set<Announcement>().CountAsync(
                a => a.AudienceScope == AudienceScope.Department && a.AudienceIds.Contains(id), ct)));
        if (references.Count > 0)
        {
            throw DomainException.InUse(references);    // 409 common.in_use, the non-zero counts
        }

        db.Remove(department);
        activity.Record(ActivityAction.Deleted, department);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
```

The `Employee`, `Candidate`, `JobOffer`, `LeavePolicy` and `Announcement` types are other modules' entities, read through the context, which API-07 allows. The list of records that make a department "in use" is the one in `02-rules/organization.md` ORG-23 (people in any state, candidates and job offers that name it, leave-policy and announcement audiences); `EntityReferences.Of` (`Common/Errors/`) keeps the kinds with a non-zero count. The foreign keys from employees, candidates and job offers with `NoAction` are the backstop (API-18); audiences are arrays without foreign keys (`03-data-model.md` DM-23), so for them the handler's count is the only guard.

**Errors** (`OrganizationErrors.cs`). The Departments slice raises only `common` codes, but it creates the module's errors file with the Organization codes of the catalogue (§3.5), so that the file's shape is fixed before the Organization package uses them.

```csharp
namespace Tenure.Api.Features.Organization;

public static class OrganizationErrors
{
    public static readonly ErrorCode HierarchyCycle =
        ErrorCode.Rule("organization.hierarchy_cycle", "A company cannot be its own parent, directly or through others.");

    public static readonly ErrorCode LastCompany =
        ErrorCode.Rule("organization.last_company", "The organization needs at least one company.");

    public static readonly ErrorCode CurrencyInUse =
        ErrorCode.Conflict("organization.currency_in_use", "The currency cannot change while amounts are recorded.");
}
```

**Route group** (`OrganizationEndpoints.cs`). The only place the module's routes are composed. The module's other groups (companies, the About page, the org chart, settings) are added here by the Organization package.

```csharp
namespace Tenure.Api.Features.Organization;

public sealed class OrganizationEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var departments = app.MapApiGroup("departments", tag: "organization");
        ListDepartments.Map(departments);
        ListDepartmentOptions.Map(departments);
        GetDepartment.Map(departments);
        CreateDepartment.Map(departments);
        UpdateDepartment.Map(departments);
        DeleteDepartment.Map(departments);
    }
}
```

**Demo seed** (`OrganizationDemoSeed.cs`) creates the six departments of `09-demo.md` and registers them in `DemoSeedContext` by key, so later seeds can place people in them.

**Tests** (`DepartmentsEndpointsTests.cs`, with the list and delete cases split into `ListDepartmentsTests.cs` and `DeleteDepartmentTests.cs` by use case, `07-testing.md` TEST-07). Each test builds its own organization with `TestOrganization` (the minimal profile of §3.4) on the run's shared `TestHost`; nothing is shared between tests. Assertions use xUnit's built-in `Assert` and `Problems.AssertAsync` for a problem body (`07-testing.md`).

```csharp
[Trait("Kind", "Integration")]
public sealed class DepartmentsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Admin_creates_a_department_and_it_appears_in_the_list()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await admin.PostAsJsonAsync("/api/v1/departments", new { name = "Research" }, Ct);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var list = await admin.GetFromJsonAsync<PagedResponse<ListDepartments.Item>>("/api/v1/departments", Ct);
        Assert.Contains(list!.Items, d => d.Name == "Research");
    }

    [Fact]
    public async Task An_employee_cannot_create_a_department()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var sam = await AuthedClient.ForAsync(await org.AddPersonAsync(Ct, "Sam Lee"), Ct);

        using var response = await sam.PostAsJsonAsync("/api/v1/departments", new { name = "Research" }, Ct);

        await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "common.forbidden");
    }

    [Fact]
    public async Task A_name_differing_only_in_case_is_a_conflict_on_the_name_field() { /* 409, common.conflict, field "name" */ }

    [Fact]
    public async Task Text_is_cleaned_before_it_is_validated_and_stored() { /* X-80: a NUL byte and CRLF */ }

    [Theory]
    public async Task A_name_empty_once_cleaned_is_a_validation_error_on_the_name_field(string? name) { /* 400, errors.name */ }
}

// DeleteDepartmentTests.cs
[Fact]
public async Task A_department_with_people_in_any_state_cannot_be_deleted() { /* 409, common.in_use, references Employee: 1 */ }
```

The exact test-support API (`TestHost`, the run's shared `ApiFactory`; `TestOrganization` and its builder methods; `AuthedClient`; `Problems`) is fixed by `07-testing.md`; the other organization's case (404 on another organization's id) is covered for every route by the sweep test of `04-security.md` and needs no per-module copy.

## 5. The API contract

The API is the source of truth for the contract. Its build writes an OpenAPI 3.1 document, which is committed; the web app's TypeScript client is generated from that document and also committed. Neither is ever written by hand.

### 5.1 Base path and versioning

| ID | Requirement |
|---|---|
| API-51 | Every application endpoint is under `/api/v1`. Only the health endpoints (API-50) and the OpenAPI document and interactive reference (API-70) are outside it, the latter two at `/api/v1/openapi.json` and `/api/v1/reference` so that the web app's one forwarding route handler (WEB-15) reaches them. |
| API-52 | The web app and the API are released together from one tag, so a contract change is made in one commit on both sides and needs no compatibility layer. The version segment stays `v1`; moving to `v2` requires an ADR. |

### 5.2 Routes

| ID | Requirement |
|---|---|
| API-53 | Routes are `/api/v1/<plural-kebab-noun>[/{id}][/<sub-resource-or-verb>]`. Ids in routes are constrained (`{id:guid}`). Routes are flat: `/api/v1/leave-requests/{id}`, not `/api/v1/leave/requests/{id}`. A state transition is a `POST` to a verb sub-path, one per transition (`POST /api/v1/leave-requests/{id}/approve`, `…/reject`, `…/cancel`), never a generic "status" field update. A child collection that only exists inside its parent is a sub-resource (`/api/v1/announcements/{id}/comments`). No route contains `get`, `all`, `list` or an organization id. |
| API-54 | Methods and success statuses: `GET` reads (200); `POST` to a collection creates (201 with a `Location` header and the created resource); `PUT` replaces the editable fields of a resource (200 with the resource); `DELETE` deletes (204); `POST` to a verb sub-path performs a transition (200 with the changed resource, or 204 when there is nothing useful to return). `PATCH` is not used. Every write is idempotent where its meaning allows (a repeated `DELETE` of a removed id is 404, a repeated transition is 409). |
| API-55 | Data about the signed-in person is under `/api/v1/me/…` (`/api/v1/me/leave-requests`, `/api/v1/me/payslip-preview`). These routes never take an employee id: "me" is the session. Records of the caller's direct reports are under `/api/v1/team/<noun>` (policy `HasDirectReports`), served by the module that owns them; everyone's records are under the plain collection (policy `Admin`, or `Compensation` for pay). A single record (`GET /api/v1/<noun>/{id}`) is readable as `04-security.md` AUTHZ-18 says. |
| API-56 | Each module owns the route prefixes in the table below, and only those. A module never maps a route under another module's prefix. A new prefix is added to this table by the integrator. |

| Module | Route prefixes (all under `/api/v1/`) |
|---|---|
| Common (files) | `files` (the download endpoint of `Common/Files/`) |
| Identity | `session`, `password-resets`, `invitations/preview`, `invitations/accept`, `me/password` |
| Setup | `instance`, `setup` (including `setup/code-check`) |
| Organization | `organization` (the current organization's settings, a singleton), `companies`, `departments`, `about`, `org-chart` |
| People | `employees` (including issuing links: `employees/{id}/invitation`, `employees/{id}/password-reset-link`), `employee-imports`, `record-comments`, `me/profile` |
| Attendance | `attendance-days`, `attendance-corrections`, `team/attendance-days`, `team/attendance-corrections`, `shifts`, `shift-assignments`, `holiday-sets`, `me/attendance`, `me/check-ins`, `me/attendance-corrections` |
| Leave | `leave-policies`, `leave-balances`, `leave-requests`, `team/leave-requests`, `team/leave-calendar`, `me/leave-balances`, `me/leave-requests` |
| Compensation | `salary-components`, `pay-structures`, `loan-types`, `loans`, `me/pay`, `me/payslip-preview`, `me/loans` |
| Expenses | `expense-categories`, `expense-requests`, `team/expense-requests`, `expense-summary`, `me/expense-requests` |
| Assets | `asset-categories`, `asset-types`, `assets`, `me/assets` |
| Documents | `document-folders`, `document-types`, `employee-documents`, `organization-documents`, `me/documents` |
| Hiring | `candidates`, `job-offers`, `me/feedback-requests` |
| Exits | `exits`, `me/exit` |
| Announcements | `announcements` |
| Praise | `praise` |
| Notifications | `me/notifications` |
| Activity | `activity`, `sign-in-activity` |
| Dashboard | `dashboard`, `team/overview`, `team/waiting`, `me/home` |
| Demo | `demo` (including `demo/switch`, `demo/start-over`, `demo/samples`) |

The endpoints that other chapters name exactly, and every anonymous endpoint, are fixed by §5.8 (API-77). The other endpoints inside each prefix follow from the module's rules chapter and the permission matrix in `04-security.md`; the module package designs them with the conventions of this chapter.

### 5.3 Lists: paging, sorting, search and filters

| ID | Requirement |
|---|---|
| API-57 | Every list that can grow with the organization is paged on the server with offset paging. Query parameters: `page` (1-based, default 1), `pageSize` (default 25, maximum 100; a larger value is 400). Response: `{ "items": [...], "total": 57, "page": 1, "pageSize": 25 }` (`PagedResponse<T>`). A page past the end returns 200 with empty `items` and the real `total`. Both types live in `Common/Persistence/` and are reused by every list; no list invents its own paging. |
| API-58 | Sorting uses one `sort` parameter holding one key, optionally prefixed with `-` for descending (`sort=name`, `sort=-startDate`). Each list declares its allowed keys and its default in a `SortKeys<T>` (API example in §4); an unknown key is 400 on `sort`. Every sort adds the id as a final tie-breaker, so paging is stable. |
| API-59 | Search uses one `q` parameter (trimmed, at most 100 characters, case-insensitive "contains" on the fields the list documents in its OpenAPI description). Filters are named query parameters in camelCase (`status`, `departmentId`, `from`, `to`); a filter that accepts several values repeats the parameter (`status=active&status=invited`). A small catalogue that feeds a select box (departments, companies, leave policies, categories, types) also has an unpaged `GET …/options` endpoint returning `[{ "id": "…", "name": "…" }]` sorted by name. People are never offered through an options endpoint, because an organization may have hundreds: pickers search the employee list with `q`. |

### 5.4 Formats on the wire

| ID | Requirement |
|---|---|
| API-60 | Bodies are JSON with camelCase property names, in UTF-8. Request bodies are accepted only as `application/json`, except uploads, which are `multipart/form-data`. |
| API-61 | Enums travel as camelCase strings (`"waiting"`, `"paidOut"`), never as numbers, in both directions. The OpenAPI document lists every allowed value, so the generated TypeScript type is a union of those strings. |
| API-62 | A calendar date is `"YYYY-MM-DD"`. A time of day is `"HH:mm:ss"`. An instant is ISO 8601 in UTC with its offset (`"2026-12-06T09:30:00+00:00"`). The web app converts instants to the organization's time zone for display (`lib/format.ts`); it never sends a local time as an instant. |
| API-63 | Generated identifiers are UUID strings under the name `id` (or `<entity>Id` in a reference). The person-readable employee number is `employeeNumber` and is never used as an id. Money amounts are JSON numbers with at most two decimals in the organization's single currency; the currency code is part of the organization settings in the session and is never repeated per amount. Calculations on money happen in the API; the web app only formats. |
| API-64 | Every property of a response is always present; a property without a value is `null`, never omitted. In requests, an optional property may be omitted or `null` with the same meaning. A stored file is downloaded with `GET /api/v1/files/{id}` (API-77); an export is a `GET` to an `/export` sub-path of its list (`/api/v1/employees/export?format=xlsx`). Both are reached by the browser as a plain link through the one origin; exports take the same filter parameters as the list they export. |

### 5.5 The OpenAPI document

| ID | Requirement |
|---|---|
| API-65 | The API uses the framework's built-in OpenAPI support. The build writes the document to `contracts/openapi.json` with the build-time document generation of the .NET SDK, so that regenerating it needs no running database. `Program.cs` detects the document-generation run and skips anything that needs a database or configuration secrets (option validation, hosted services, migrations). The document is OpenAPI 3.1 and its content is deterministic: building twice without a code change produces a byte-identical file. After generation, the build runs `scripts/compact-openapi.mjs` with Node to compact the document, so building the API needs Node on `PATH` (the version of `.node-version`). |
| API-66 | Schema names are unique and stable. A nested record is named after its declaring class plus its own name (`CreateDepartment.Request` becomes `CreateDepartmentRequest`, `ListDepartments.Item` becomes `ListDepartmentsItem`); a top-level record keeps its name (`DepartmentResponse`). The platform sets this naming rule once in `Common/OpenApi/`, because the default naming would give every nested `Request` the same name. |
| API-67 | A non-nullable member of a request or response record is marked `required` in the schema, and a nullable one is marked nullable, so that the generated TypeScript types say exactly which properties may be `null` and none is silently optional. |
| API-68 | Each operation's `operationId` is its use-case class name (`ListDepartments`), set with `.WithName`. Operation ids are unique across the API (an architecture test checks it). Each operation's tag is its module's tag (§2.2); one tag per module keeps each module's generated client in its own file. |
| API-69 | Each operation carries `x-tenure-policy` with the name of its authorization policy, or `anonymous` (API-26). The value is added by an operation transformer from the endpoint's metadata, never written by hand. |
| API-70 | The API also serves the document at `/api/v1/openapi.json` and an interactive reference at `/api/v1/reference` only when `Tenure:ApiReference:Enabled` is `true`. The default is `false`; the hosted demo turns it on. The reference package is named in `06-tooling.md`. |

### 5.6 The generated TypeScript client

The client is generated by **Orval** with its TanStack Query output and its fetch HTTP client. Orval reads `contracts/openapi.json` and needs no TypeScript compiler API, which is why it was chosen for TypeScript 7 (`06-tooling.md`).

`apps/web/orval.config.ts`, in outline (the work package that lands the foundation confirms each option name against the pinned Orval version and records the final file):

```ts
import { defineConfig } from "orval";

export default defineConfig({
  tenure: {
    input: { target: "../../contracts/openapi.json" },
    output: {
      mode: "tags-split",                     // one file per module tag
      target: "src/lib/api/generated",
      schemas: "src/lib/api/generated/model", // one file per schema
      client: "react-query",
      httpClient: "fetch",
      clean: true,
      override: {
        mutator: { path: "src/lib/api/fetcher.ts", name: "apiFetch" },
        fetch: { includeHttpResponseReturnType: false }, // functions resolve to the body
        query: { useQuery: true, signal: true },
      },
    },
  },
});
```

What it produces for each operation, using the Departments tag as the example (`src/lib/api/generated/organization/organization.ts`):

| Generated export | Use |
|---|---|
| `listDepartments(params)` | the plain request function; rarely used directly |
| `getListDepartmentsQueryKey(params?)` | the query key; called with no argument it is the prefix that matches every page and filter of the list |
| `getListDepartmentsQueryOptions(params)` | the options object for `useQuery` or `queryClient.prefetchQuery` |
| `useListDepartments(params)` | the query hook used by client components |
| `useCreateDepartment()`, `useUpdateDepartment()`, `useDeleteDepartment()` | mutation hooks; variables are `{ data }`, `{ id, data }` and `{ id }` |
| `model/createDepartmentRequest.ts`, `model/departmentResponse.ts`, … | the request and response types |

| ID | Requirement |
|---|---|
| API-71 | `pnpm gen:api` (a root command, `06-tooling.md`) builds the API, which writes `contracts/openapi.json`, then runs Orval, which rewrites `apps/web/src/lib/api/generated/` from scratch. Both outputs are committed and marked `linguist-generated` in `.gitattributes`. They are excluded from lint, format and the dead-code check. |
| API-72 | Nobody edits a generated file. A type the web app needs that the API does not return is a sign the API response is missing a field: change the API, regenerate. Hand-written copies of API types in `apps/web` are not allowed (enforced by the import rules in `06-tooling.md`). |
| API-73 | Every generated request goes through one hand-written function, `apiFetch` in `src/lib/api/fetcher.ts` (Orval's mutator). In the browser it sends the request to the same origin with `credentials: "same-origin"`. On a non-2xx response it reads the ProblemDetails body and throws an `ApiError` (`src/lib/api/problem.ts`) carrying `status`, `code`, `title`, `detail`, `errors` and `traceId`. On 204 it resolves to `undefined`. It sets `Content-Type` and `Accept`, passes through unchanged the headers the generated call gives it (such as the `Idempotency-Key` of `POST /api/v1/demo`, `09-demo.md`), adds no other header and no retries, and is the only code in the web app that calls `fetch` for the API, except the two server-side reads of WEB-21 and the forwarding route handler of WEB-15. |

### 5.7 Drift between the API and the client

| ID | Requirement |
|---|---|
| API-74 | Drift is detected by regeneration: the pre-push hook and `pnpm verify` run `pnpm gen:api` and then `git diff --exit-code -- contracts/ apps/web/src/lib/api/generated/`. Any difference means someone changed the API without regenerating, or edited a generated file, and fails the check. On a merge conflict in either path, take either side and run `pnpm gen:api`; never merge generated files by hand. |

### 5.8 Platform endpoints the web app depends on

| ID | Requirement |
|---|---|
| API-75 | `GET /api/v1/session` (Identity, anyone signed in; 401 otherwise) returns what the web app needs to render the shell and guard its areas: `user` (`id`, `employeeId`, `displayName`, `email`, `pictureUrl`), `organization` (`name`, `logoUrl`, `timeZone`, `currency`, `isDemo`, `demoEndsAt`, `demoPerson`), and `capabilities` (`isAdmin`, `isManager`, `hasCompensationPermission`, `hasFeedbackRequests`). `demoPerson` is `"hrAdmin"`, `"teamLead"` or `"contributor"` in a demo organization and `null` otherwise; `demoEndsAt` is `null` outside a demo. `isManager` is true when the person has at least one direct report today; `hasFeedbackRequests` is true when the person is the feedback provider of at least one candidate task not yet Passed or Failed (`02-rules/dashboard-and-activity.md` DASH-25). The demo bar's own data (the three people, the changes left) comes from `GET /api/v1/demo` (`09-demo.md` DEMO-33). The web app reads these facts only from here. `POST /api/v1/session` signs in and answers 204 with the session cookie and no body; the client then reads `GET /api/v1/session`. `DELETE /api/v1/session` signs out and answers 204. Their behaviour is in `04-security.md`. |
| API-76 | `GET /api/v1/instance` (Setup, anonymous) returns `{ "setupRequired": bool, "demoEnabled": bool, "demoLifetimeHours": int }` (`08-self-hosting.md` HOST-50). The web app uses it to decide what `/` shows, whether `/setup` exists (WEB-10, WEB-11) and what the landing page says about the demo's lifetime. It returns nothing else, because it is public. |
| API-77 | The endpoints below are fixed by name, because other chapters or the web platform depend on them. Each is in its module's prefix (API-56); "anonymous" endpoints are exactly the anonymous list of `04-security.md` AUTHZ-02, and the endpoint test checks that list. |
| API-78 | A change to the table of API-77 is made here first, by the integrator, and then in the chapter that defines the endpoint's behaviour. |

| Method and path | Module | Who may call | Success | Behaviour |
|---|---|---|---|---|
| `POST /api/v1/session` | Identity | anonymous | 204 and the session cookie | `04-security.md` SEC-02, SEC-03 |
| `GET /api/v1/session` | Identity | anyone signed in | 200, the session of API-75 | API-75 |
| `DELETE /api/v1/session` | Identity | anonymous; with a valid session it rotates the security stamp, and in every case it deletes the cookie (`04-security.md` SEC-10) | 204 | `04-security.md` |
| `POST /api/v1/password-resets` | Identity | anonymous | 202, empty, whatever the email | SEC-23 |
| `POST /api/v1/password-resets/complete` | Identity | anonymous | 204 | SEC-24; 403 `demo.feature_disabled` in a demo organization (SEC-40) |
| `POST /api/v1/invitations/preview` | Identity | anonymous, rate-limited as accepting an invitation (SEC-30) | 200, `{ "displayName", "organizationName" }` | SEC-87 (D70); an unknown, used, revoked or expired token gets 400 `identity.link_invalid`, as accepting; 403 `demo.feature_disabled` for a token of a demo organization |
| `POST /api/v1/invitations/accept` | Identity | anonymous | 204 | SEC-24; 403 `demo.feature_disabled` in a demo organization |
| `PUT /api/v1/me/password` | Identity | anyone signed in | 204 | SEC-18; 403 `demo.feature_disabled` in a demo organization |
| `GET /api/v1/instance` | Setup | anonymous | 200, API-76 | `08-self-hosting.md` HOST-50 |
| `POST /api/v1/setup/code-check` | Setup | anonymous, while setup is open (404 otherwise) | 204; 403 `setup.invalid_code` | HOST-53, `04-security.md` SEC-34 |
| `POST /api/v1/setup` | Setup | anonymous, while setup is open (404 otherwise) | 201 and the new Admin's session cookie | HOST-55 to HOST-57, SEC-33 |
| `POST /api/v1/employees/{id}/invitation` | People | Admin | 200, `{ "delivery": "email" }` or `{ "delivery": "link", "link", "expiresAt" }` | SEC-22, HOST-72; in a demo organization the link is always shown (SEC-41) |
| `POST /api/v1/employees/{id}/password-reset-link` | People | Admin | 200, as above | same |
| `GET /api/v1/job-offers/{id}/pay` | Hiring | compensation permission | 200, `{ "basicSalary", "paymentMethod" }` | `02-rules/hiring.md` HIRE-21, `04-security.md` AUTHZ-18 |
| `PUT /api/v1/job-offers/{id}/pay` | Hiring | compensation permission | 200, as `GET` | same; the offer's own requests and responses carry neither field |
| `GET /api/v1/files/{id}` | Common (files) | anyone signed in who may read the record the file belongs to | 200, the file | SEC-52, HOST-62 |
| `GET /api/v1/demo` | Demo | anonymous; 404 without a live demo session | 200, `{ "currentPerson", "people", "expiresAt", "changesLeft" }` | `09-demo.md` DEMO-33 |
| `POST /api/v1/demo` | Demo | anonymous, with an `Idempotency-Key` header | 201 and the session cookie; 200 on a replay of the same key | `09-demo.md` DEMO-03, `04-security.md` SEC-38 |
| `POST /api/v1/demo/switch` | Demo | anyone signed in, in a demo organization (else 403 `demo.only`) | 204 and a new session cookie | `09-demo.md` DEMO-28 |
| `POST /api/v1/demo/start-over` | Demo | anonymous (an ended demo cookie is accepted), with an `Idempotency-Key` header | as `POST /api/v1/demo` | `09-demo.md` |
| `GET /api/v1/demo/samples?purpose=<field>` | Demo | anyone signed in, in a demo organization (else 403 `demo.only`) | 200, `[{ "key", "name", "contentType" }]`, the samples of `09-demo.md` DEMO-44 that suit the field | `09-demo.md` DEMO-43 |
| `GET /api/v1/openapi.json`, `GET /api/v1/reference` | platform | anonymous, only while `Tenure:ApiReference:Enabled` (404 otherwise) | 200 | API-70 |
| `GET /health/live`, `GET /health/ready` | platform | anonymous, outside `/api/v1` | 200, or 503 when not ready | API-50 |

Every `/api/v1/demo*` endpoint answers 404 when the demo is disabled (`09-demo.md` DEMO-04).

## 6. Frontend

The web app is a Next.js App Router application in `apps/web`, written in TypeScript 7 with Tailwind CSS. Its visual rules, components and their variants are in [`10-interface.md`](10-interface.md); this section fixes the structure.

### 6.1 Route groups and the three areas

The product has three areas (`01-product.md`): **Me** (everyone signed in), **My team** (people with direct reports) and **Organization** (Admins). They shape the route tree: Me pages sit at the top level of the signed-in group, My team pages under `/team`, and Organization pages under `/admin`, the guarded admin group. No URL carries an organization segment; the organization comes only from the session.

```
src/app/
├── layout.tsx                    # <html>, fonts, theme, providers (query client, URL state)
├── globals.css                   # Tailwind entry and design tokens (10-interface.md)
├── not-found.tsx                 # 404 outside the application shell
├── global-error.tsx              # last-resort error page
├── health/route.ts               # GET /health for the container health check
├── api/v1/[...path]/route.ts     # forwards /api/v1/* to the API (WEB-15)
├── (landing)/page.tsx            # /           (WEB-10, 10-interface.md UI-78)
├── (marketing)/                  # the demo pages, no shell
│   ├── layout.tsx                # the stage they share (10-interface.md UI-76)
│   ├── demo/page.tsx             # /demo       (09-demo.md)
│   └── demo/ended/page.tsx       # /demo/ended (09-demo.md DEMO-27)
├── (auth)/                       # sign-in screens: grey borderless card, no shell
│   ├── layout.tsx
│   ├── sign-in/page.tsx
│   ├── forgot-password/page.tsx
│   ├── reset-password/page.tsx
│   ├── activate/page.tsx
│   └── setup/page.tsx
├── (dev)/components/page.tsx     # the component gallery of 10-interface.md; notFound() in production
└── (app)/                        # requires a session; renders the application shell
    ├── layout.tsx                # reads the session, redirects to sign-in without one
    ├── error.tsx  loading.tsx  not-found.tsx
    ├── home/  attendance/  leave/  expenses/  pay/  loans/  assets/  documents/  exit/
    ├── feedback-requests/  people/  org-chart/  about/  announcements/  praise/  notifications/  settings/
    ├── team/                     # My team
    │   └── layout.tsx            # requires capabilities.isManager, else not found
    └── admin/                    # Organization: the guarded admin group
        ├── layout.tsx            # requires capabilities.isAdmin, else not found
        └── compensation/layout.tsx   # also requires hasCompensationPermission, else not found
```

| ID | Requirement |
|---|---|
| WEB-01 | The route groups are exactly `(landing)` (the page at `/` alone, which has no shared layout), `(marketing)` (the demo pages), `(auth)` and `(app)`, plus `(dev)`, which holds only the component gallery of `10-interface.md` and calls `notFound()` when built for production. Inside `(app)`, Me pages are top-level folders, My team pages are under `team/` and Organization pages under `admin/`. A page's folder decides its area and its guard; no page checks access in its own code. |
| WEB-02 | `(app)/layout.tsx` calls `getSession()` (WEB-21); with no session it redirects to `/sign-in?next=<path>`. `team/layout.tsx` calls `notFound()` unless `capabilities.isManager`; `admin/layout.tsx` calls `notFound()` unless `capabilities.isAdmin`; `admin/compensation/layout.tsx` calls `notFound()` unless `capabilities.hasCompensationPermission`. A person who opens an area they cannot use sees "page not found", which reveals nothing. These guards are for navigation only: the API enforces every rule again on every request. |
| WEB-03 | A `page.tsx` is thin: it exports `metadata` (the page title) and renders one component from its module's `features/` folder. It contains no data fetching, no state and no business markup. Layouts other than the ones listed in this section are not added without the integrator. |
| WEB-04 | A record that people reach from a notification or a link has one canonical page, the same for everyone allowed to see it: `/leave/requests/[id]` is opened by the requester, their manager and an Admin alike. The page sits in the Me area because anyone signed in may open the URL; the API answers 403 to a person of the organization who may not see it, and the page shows the shared "no access" state (WEB-41); a record of another organization answers 404. |
| WEB-05 | After sign-in, and when a signed-in person opens `/sign-in` or `/forgot-password`, the person is sent to their home: `/admin/dashboard` for an Admin, `/home` for everyone else (`homeFor(session)` in `lib/routes.ts`, `01-product.md` PROD-37). `/` depends on the demo (WEB-10): with the demo enabled it is the landing page for everyone, with a "Continue current demo" action to their home for a person in a live demo; with the demo disabled it redirects a signed-in person to their home and anyone else to `/sign-in` (or to `/setup` while setup is open). A `next` parameter is honoured only when it is a path inside the application (it starts with a single `/`), so it can never send the person to another site. `/activate` and `/reset-password` render for anyone holding a link, signed in or not (WEB-07). |

### 6.2 The route table

Every page of the product. "Who may open" uses the access words of the specification; it is enforced by the area guards of WEB-02 for navigation and by the API for data. "Package" is the work package of [`11-work-packages.md`](11-work-packages.md) that owns the page's folder.

**Public and sign-in pages**

| Path | Page | Area | Who may open | Package |
|---|---|---|---|---|
| `/` | Landing page for everyone when the demo is enabled ("Start new demo" and "Continue current demo" inside a live demo); otherwise a redirect (WEB-05, WEB-10) | public | anyone | WP-21 |
| `/demo` | Demo provisioning, the "ready" screen with the three demo people, and the busy and capacity states (`09-demo.md`) | public | anyone; only when the demo is enabled, else not found | WP-21 |
| `/demo/ended` | "This demo has ended", with "Start new demo" (`09-demo.md` DEMO-27) | public | anyone; only when the demo is enabled, else not found | WP-21 |
| `/sign-in` | Sign in with email and password | public | anyone not signed in | WP-02 |
| `/forgot-password` | Ask for a reset link | public | anyone not signed in | WP-02 |
| `/reset-password#token=…` | Choose a new password from a reset link | public | anyone holding a valid link | WP-02 |
| `/activate#token=…` | Greets the person by name with the organization's name (`POST /api/v1/invitations/preview`, D70), then the password form that activates the account | public | anyone holding a valid link | WP-02 |
| `/setup` | First-run setup (`08-self-hosting.md`) | public | anyone with the setup code; exists only while setup is open (HOST-51), else not found | WP-02 |

**Me** (anyone signed in)

| Path | Page | Who may open | Package |
|---|---|---|---|
| `/home` | Employee home: today's check-in, balances, own requests, latest announcements | anyone signed in | WP-20 |
| `/attendance` | My attendance: check in and out, my days, monthly summary, my correction requests | anyone signed in | WP-12 |
| `/attendance/corrections/[id]` | One attendance correction (canonical) | self, manager of the person, Admin | WP-12 |
| `/leave` | My leave: balances and requests, request leave | anyone signed in | WP-13 |
| `/leave/requests/[id]` | One leave request (canonical) | self, manager of the person, Admin | WP-13 |
| `/expenses` | My expense requests | anyone signed in | WP-15 |
| `/expenses/new` | Submit an expense request (full form page) | anyone signed in | WP-15 |
| `/expenses/[id]` | One expense request (canonical) | self, manager of the person, Admin | WP-15 |
| `/pay` | My pay structure and this month's payslip preview | anyone signed in (own pay only) | WP-14 |
| `/loans` | My loans, request one | anyone signed in | WP-14 |
| `/loans/[id]` | One loan (canonical) | self, Admin | WP-14 |
| `/assets` | Assets I hold | anyone signed in | WP-16 |
| `/documents` | My documents and the organization's documents | anyone signed in | WP-16 |
| `/documents/[id]` | One of my documents (canonical) | self, Admin | WP-16 |
| `/exit` | My resignation: file, follow, withdraw | anyone signed in | WP-17 |
| `/feedback-requests` | Candidate tasks assigned to me as feedback provider, with the feedback I record on each (`02-rules/hiring.md`) | anyone signed in; in the navigation only for a feedback provider (`01-product.md`) | WP-17 |
| `/people` | Directory | anyone signed in | WP-11 |
| `/people/[id]` | Profile: the directory card for everyone; private details for self and Admins; Admin actions (edit, invite, end employment, suspend access, comments) | anyone signed in (the API decides which sections) | WP-11 |
| `/org-chart` | Organization chart | anyone signed in | WP-10 |
| `/about` | About the organization: mission, values, milestones, board; Admins edit in place | anyone signed in | WP-10 |
| `/announcements` | Announcement feed; Admins post | anyone signed in | WP-18 |
| `/announcements/[id]` | One announcement with its comments (canonical) | anyone signed in who is in its audience | WP-18 |
| `/praise` | Praise wall, give praise | anyone signed in | WP-18 |
| `/notifications` | All my notifications | anyone signed in | WP-18 |
| `/settings` | Account settings: theme and change password; in a demo organization the password section shows "Not available in the demo" (`04-security.md` SEC-40) | anyone signed in | WP-02 |

**My team** (a person with at least one direct report)

| Path | Page | Who may open | Package |
|---|---|---|---|
| `/team` | Overview: my direct reports, who is away today, pending count | manager | WP-20 |
| `/team/approvals` | Leave requests, attendance corrections and expense requests of my direct reports waiting for me | manager | WP-20 |
| `/team/calendar` | Team leave calendar | manager | WP-20 |
| `/team/attendance` | Attendance days of my direct reports, read-only | manager | WP-12 |

**Organization** (Admin)

| Path | Page | Who may open | Package |
|---|---|---|---|
| `/admin/dashboard` | Admin dashboard, including the sign-in activity card | Admin | WP-20 |
| `/admin/employees` | Everyone in the organization in every state, invitations, export | Admin | WP-11 |
| `/admin/employees/new` | Add an employee | Admin | WP-11 |
| `/admin/employees/import` | Employee import: upload, preview, confirm | Admin | WP-11 |
| `/admin/companies` | Companies | Admin | WP-10 |
| `/admin/companies/new` | Add a company (full form page) | Admin | WP-10 |
| `/admin/companies/[id]` | One company with its comments | Admin | WP-10 |
| `/admin/companies/[id]/edit` | Edit a company (full form page) | Admin | WP-10 |
| `/admin/departments` | Departments (the reference slice) | Admin | WP-04, then WP-10 |
| `/admin/settings` | Organization settings | Admin | WP-10 |
| `/admin/attendance` | Everyone's attendance; admin edits | Admin | WP-12 |
| `/admin/attendance/corrections` | All attendance corrections | Admin | WP-12 |
| `/admin/shifts` | Shifts and assignments | Admin | WP-12 |
| `/admin/shifts/new` | Add a shift (full form page) | Admin | WP-12 |
| `/admin/shifts/[id]/edit` | Edit a shift (full form page) | Admin | WP-12 |
| `/admin/holidays` | Holiday sets | Admin | WP-12 |
| `/admin/leave` | All leave requests | Admin | WP-13 |
| `/admin/leave/policies` | Leave policies | Admin | WP-13 |
| `/admin/leave/policies/new` | Add a leave policy (full form page) | Admin | WP-13 |
| `/admin/leave/policies/[id]/edit` | Edit a leave policy (full form page) | Admin | WP-13 |
| `/admin/leave/balances` | Balances and manual adjustments | Admin | WP-13 |
| `/admin/compensation` | Everyone's pay structure | compensation permission | WP-14 |
| `/admin/compensation/components` | Salary components | compensation permission | WP-14 |
| `/admin/loans` | All loans and loan types | Admin | WP-14 |
| `/admin/expenses` | All expense requests; mark paid | Admin | WP-15 |
| `/admin/expenses/categories` | Expense categories and their fields | Admin | WP-15 |
| `/admin/expenses/summary` | Expense summary | Admin | WP-15 |
| `/admin/assets` | Assets | Admin | WP-16 |
| `/admin/assets/[id]` | One asset with its history | Admin | WP-16 |
| `/admin/assets/categories` | Asset categories and types | Admin | WP-16 |
| `/admin/documents` | Employee documents: verification and the expiring list | Admin | WP-16 |
| `/admin/documents/types` | Document folders and types | Admin | WP-16 |
| `/admin/documents/organization` | Organization documents and folders | Admin | WP-16 |
| `/admin/hiring` | Candidates | Admin | WP-17 |
| `/admin/hiring/[id]` | One candidate: tasks, offers, "Hire" | Admin | WP-17 |
| `/admin/exits` | Exits, with status tabs | Admin | WP-17 |
| `/admin/exits/[id]` | One exit | Admin | WP-17 |
| `/admin/activity` | Audit trail | Admin | WP-18 |

| ID | Requirement |
|---|---|
| WEB-06 | The tables above are the complete page list. A page that is not in them is not built; a needed page is added here and in `lib/routes.ts` by the integrator first. Tabs inside a page (for example status tabs on `/admin/exits`) are URL state (WEB-30), not separate routes. Dialogs and sheets have no route. |
| WEB-07 | Tokens in reset and invitation links travel in the URL fragment (`/activate#token=…`, `/reset-password#token=…`, `04-security.md` SEC-22), so they never reach the web server. The page reads the fragment on the client, removes it from the address bar with `history.replaceState`, and sends the token to the API in the request body. When the browser holds a session of a demo organization (`GET /api/v1/session` answers with `organization.isDemo`), the page shows at once that passwords are not set in the demo (SEC-41), with "Back to the demo". Otherwise the form is shown; if the API answers 403 `demo.feature_disabled` (to the invitation preview or to the submit), the page replaces the form with that explanation. Token format, lifetime and single use are in `04-security.md`. |
| WEB-08 | Printing (for example the payslip preview) uses print styles on the normal page (`10-interface.md`); there are no print routes and no PDF generation. |
| WEB-09 | The command search, opened from the sidebar footer (`10-interface.md` UI-52, `01-product.md`), searches page names from `lib/routes.ts` and people through the employee list endpoint with `q`. It has no route of its own. |
| WEB-10 | `/` is a server component that reads `GET /api/v1/instance` and the session: when the demo is enabled it renders the landing page for everyone (`10-interface.md` UI-78: a page of its own with the "Try demo" action leading to `/demo`, and, for a session in a live demo organization, "Start new demo" in its place and a "Continue current demo" action to `homeFor(session)`); otherwise, when setup is required, it redirects to `/setup` (setup is never open while the demo is enabled, `08-self-hosting.md`); otherwise to the person's home when signed in, or to `/sign-in`. |
| WEB-11 | `/setup` renders only while `setupRequired` is true and otherwise calls `notFound()`. Every `(auth)` page redirects to `/setup` while setup is required, so a fresh installation always leads there (`08-self-hosting.md`). |
| WEB-12 | `/demo` and `/demo/ended` call `notFound()` when the demo is not enabled. Their states and behaviour are in `09-demo.md`. |

### 6.3 Reaching the API: one origin

The browser talks only to the web app's origin. One catch-all route handler of the web app forwards `/api/v1/*` to the API on the private network, reading the target at request time.

```ts
// apps/web/src/app/api/v1/[...path]/route.ts (outline)
import { env } from "@/lib/env";

async function forward(request: Request): Promise<Response> {
  const url = new URL(request.url);
  const target = new URL(url.pathname + url.search, env.API_INTERNAL_URL); // read per request
  const headers = new Headers(request.headers);                            // Cookie, Content-Type, Origin, Idempotency-Key …
  headers.delete("host");
  const upstream = await fetch(target, {
    method: request.method,
    headers,
    body: request.method === "GET" || request.method === "HEAD" ? undefined : request.body,
    duplex: "half",                                                        // stream the body, uploads included
    redirect: "manual",
    cache: "no-store",
  });
  return new Response(upstream.body, { status: upstream.status, headers: upstream.headers }); // Set-Cookie unchanged
}

export { forward as GET, forward as POST, forward as PUT, forward as DELETE };
```

`next.config.ts` sets `output: "standalone"`, `typedRoutes: true` and `poweredByHeader: false`, and has no `rewrites()`.

| ID | Requirement |
|---|---|
| WEB-13 | The browser reaches the API only through the forwarding route handler of `/api/v1/*` on the web app's own origin (WEB-15). There is therefore no CORS configuration on the API and the session cookie is first-party. The API is not published on a public port (`08-self-hosting.md`). |
| WEB-14 | The forwarding target is `API_INTERNAL_URL`, defaulting to `http://api:8080`, the API service of `compose.yaml`, read at request time by the route handler of WEB-15 through `src/lib/env.ts`. `next.config.ts` reads no environment variable. |
| WEB-15 | One catch-all route handler, `src/app/api/v1/[...path]/route.ts`, forwards method, path, query, headers, body and cookies to `API_INTERNAL_URL` read at request time, and returns the API's status, headers (`Set-Cookie` included) and body unchanged. It is the only route under `src/app/api/`. The foundation package proves three things in the built standalone image before feature work relies on it: `Set-Cookie` and `Cookie` pass through unchanged; a multipart upload of the largest allowed size passes through; and a `ProblemDetails` error body arrives intact. The result is recorded in `docs/development.md`. Demo provisioning is a single request (`09-demo.md`), so no response streaming is needed. |
| WEB-16 | `src/proxy.ts` (the request-boundary file of Next.js) matches every page: its `matcher` excludes only `/api/`, `/_next/static`, `/_next/image`, `/health` and the metadata files of `10-interface.md` UI-20 (`/icon.svg`, `/apple-icon.png`, the manifest icons and `/manifest.webmanifest`), so that API requests (and their bodies) never pass through it. For every page it does two things: it sets the per-request CSP nonce of `04-security.md` SEC-63, and, for a page inside `(app)` without the session cookie, it redirects to `/sign-in?next=<path>`. It never calls the API and never decodes the cookie; the redirects that need the session (WEB-05, WEB-10) are made by the pages and layouts. The cookie name comes from one constant in `src/lib/session/cookie.ts`, matching `04-security.md`. |

### 6.4 The data layer

There is one way data reaches a component: the generated TanStack Query hooks, called in client components.

| ID | Requirement |
|---|---|
| WEB-17 | Client components read with the generated query hooks (`useListDepartments(params)`) and write with the generated mutation hooks (`useCreateDepartment()`), all from `src/lib/api/generated/`. There are no server actions (`"use server"` is not used anywhere), no `fetch` or HTTP library calls outside `src/lib/api/`, `src/lib/session/` and the forwarding route handler of WEB-15, no data fetching in `useEffect`, and no `router.refresh()` for data. The lint rules that enforce this are in `06-tooling.md`. |
| WEB-18 | After a successful mutation the component invalidates the queries it affected with the generated key functions called without parameters (`getListDepartmentsQueryKey()`), which match every page and filter of that list, plus the record's own key when it has one. Each feature keeps these invalidations in one small function per aggregate (for example the hook `useInvalidateDepartments(id?)`) so that every mutation of the aggregate refreshes the same set. No optimistic updates in the first release. |
| WEB-19 | One `QueryClient` per browser tab is created in `src/lib/api/query-client.ts` and provided by the root layout. Defaults: `staleTime` 30 seconds; no retry for an `ApiError` with a status below 500; one retry for network errors and 5xx; refetch on window focus. A query or mutation that fails with 401 is handled once, globally, in the query and mutation caches: `demo.expired` sends the browser to `/demo/ended`, anything else to `/sign-in?next=<current path>`. |
| WEB-20 | No client-side state store library is used. Server data lives in TanStack Query, the session in a React context, table state in the URL (§6.6), and everything else in component state. Private records (pay, documents, personal details) are never written to `localStorage`, `sessionStorage` or IndexedDB; only the theme choice is persisted (`10-interface.md`). |
| WEB-21 | The server reads two things from the API: the session (`get-session.ts`) and the instance facts (`src/lib/session/get-instance.ts`, under the same rules, read by `/`, `/setup` and the `(auth)` pages). `getSession()` in `src/lib/session/get-session.ts` (marked `server-only`, memoised per request with React `cache`) calls `GET {API_INTERNAL_URL}/api/v1/session` with the incoming request's `Cookie` header and no caching, and returns the session or `null` on 401. `(app)/layout.tsx` passes it to `SessionProvider`, and client components read it with `useSession()`. These two reads are the only server-side API calls; the forwarding of WEB-15 only passes the browser's own requests on. |
| WEB-22 | Server components do not prefetch page data in the first release. Every page already has a loading state, the API is on the same private network, and a server prefetch would need a second, cookie-forwarding variant of every generated call: a second data path for a speed gain nobody has measured. A later need goes through an ADR. |
| WEB-23 | When the session changes identity (sign-in, sign-out, switching demo person), the app does a full navigation (`window.location.assign(homeFor(session))`), which discards every cached query of the previous person. |

### 6.5 Forms

| ID | Requirement |
|---|---|
| WEB-24 | Every form uses react-hook-form with a zod schema and `zodResolver`. The schema lives in `features/<module>/schemas.ts`, is named `<thing>Schema`, and is checked against the generated request type with `satisfies z.ZodType<GeneratedRequest>`, so that a change in the API's request record breaks the type-check of the form that sends it. The schema repeats the API's limits (required, maximum lengths, ranges) for early feedback; the API stays the authority. |
| WEB-25 | Forms are presented in the container `10-interface.md` UI-45 chooses: `FormDialog` or `FormSheet` for a short form, a full form page (its own `/new` or `/[id]/edit` route, §6.2) for a long one. Every control is the shared `Field` with its variant (`text`, `textarea`, `number`, `select`, …), which wires its label, hint, error message, `aria-describedby` and `aria-invalid`; features never wire these by hand. Every signed-in page renders `Page`, then `PageHeader`, then its content (UI-37). |
| WEB-26 | A failed submit is handled by `applyProblemDetails(form, error, codeToField?)` in `src/lib/api/problem.ts`: for `common.validation_failed` and `common.invalid_reference` it puts each message from `errors` on the matching field (JSON path `items[0].amount` becomes form path `items.0.amount`); for `common.conflict` it puts `title` on the field named by `field`; for a module code listed in `codeToField` (for example `{ "people.manager_ended": "managerId" }`) it puts `title` on that field; for any other `ApiError` it sets a form-level error with `detail` or `title`; for an error that is not an `ApiError` it rethrows, so the error boundary shows it. The submit button is disabled while the mutation is pending. |
| WEB-27 | Success is confirmed with the one notification helper (`notify.success`, `10-interface.md`), then the dialog closes. Irreversible deletes of a named record use `ConfirmDialog` with `variant="typed"`, which asks the person to type the record's name; other confirmations use `variant="plain"` (`10-interface.md` UI-28). `problemMessage(error, "department")` (`src/lib/api/problem.ts`) turns a `common.in_use` refusal into the sentence of `02-rules/cross-cutting.md` X-32 from its `references` ("This department is used by 3 people."). |

### 6.6 URL state for tables

| ID | Requirement |
|---|---|
| WEB-28 | A table's page, page size, sort, search text and filters live in the URL query string through `nuqs`, so that a list view can be bookmarked, shared and restored with the back button. Parameter names are the API's (`page`, `pageSize`, `sort`, `q`, and the filter names), so the URL state is passed unchanged to the generated hook. |
| WEB-29 | One hook, `useTableState({ defaultSort, filters })` in `src/components/shared/data-table/use-table-state.ts`, owns this for every table. Values equal to their default are left out of the URL. Typing in the search box updates the URL with `history: "replace"` at most every 300 ms; page, sort and filter changes use `"push"`. Any change to `q`, sort or a filter resets `page` to 1. |
| WEB-30 | Tabs on a page that switch a list's status filter are the same filter parameter (`?status=approved`), not a separate state. Whether a dialog is open is component state and is not put in the URL. |

### 6.7 Components and the import rules

```
src/features/<module>/
├── components/            # this module's components, one per file, kebab-case names
├── hooks/                 # optional: use-*.ts hooks specific to this module
├── schemas.ts             # this module's zod schemas
└── *.test.ts(x)           # tests beside the file they test
```

| From \ may import | `app/` | `features/<same>` | `features/<other>` | `components/ui` | `components/shared` | `components/layout` | `lib/` (except `lib/api/generated`) | `lib/api/generated` |
|---|---|---|---|---|---|---|---|---|
| `app/` | yes | yes | yes | yes | yes | yes | yes | no |
| `features/<module>` | no | yes | **no** | yes | yes | no | yes | yes |
| `components/ui` | no | no | no | yes | no | no | `lib/utils.ts` only | no |
| `components/shared` | no | no | no | yes | yes | no | yes | no |
| `components/layout` | no | no | no | yes | yes | yes | yes | yes |
| `lib/` | no | no | no | no | no | no | yes | yes (`lib/api` only) |

| ID | Requirement |
|---|---|
| WEB-31 | Imports follow the table above, enforced by the boundaries lint rule (`06-tooling.md`). In particular a feature never imports another feature: a component two modules need moves to `components/shared` (through the integrator), and data two modules need comes from the generated client, which every feature may use. `components/shared` is presentational: it receives data through props and never calls the API, so that it stays reusable and testable. |
| WEB-32 | There are no barrel files (`index.ts` that re-exports a folder) outside the generated client, and no default exports except where Next.js requires them (`page.tsx`, `layout.tsx`, `error.tsx`, `loading.tsx`, `not-found.tsx`, `global-error.tsx`, `route.ts` handlers export named methods) and in configuration files. Every file stays under 300 lines. |
| WEB-33 | Some shell slots show module data (the notification bell, the demo bar, the people part of the command search). Their components live in the owning module's folder (`features/notifications/components/notification-bell.tsx`, `features/demo/components/demo-bar.tsx`, `features/people/components/command-search.tsx`) and are placed into the shell by `(app)/layout.tsx`, which may import features. The web platform package creates each as a stub with its final exported name and props; the owning module package replaces the body and keeps the name and props. |

### 6.8 The route and navigation registry

`src/lib/routes.ts` is the single place a path string is written. It is written complete, from the route table of §6.2, by the web platform package.

```ts
// src/lib/routes.ts (outline)
export const routes = {
  home: "/home",
  leave: "/leave",
  leaveRequest: (id: string) => `/leave/requests/${id}`,
  person: (id: string) => `/people/${id}`,
  team: {
    overview: "/team",
    approvals: "/team/approvals",
    calendar: "/team/calendar",
    attendance: "/team/attendance",
  },
  admin: { dashboard: "/admin/dashboard", departments: "/admin/departments" /* … */ },
  // … every route of §6.2
} as const;

export type NavRequirement = "signedIn" | "manager" | "admin" | "compensation" | "feedbackProvider";
export type NavItem = { label: string; href: Route; icon: IconName; requires: NavRequirement };
export type NavSection = { area: "me" | "team" | "organization"; label: string; items: NavItem[] };

export const navigation: NavSection[] = [/* the entries of 01-product.md, in its order */];
export function homeFor(session: Session): Route { /* WEB-05 */ }
export function notificationHref(target: NotificationTarget): Route { /* one case per target kind */ }
```

| ID | Requirement |
|---|---|
| WEB-34 | Every `href`, `redirect` and `router.push` target in the app comes from `routes`. Typed routes are on in `next.config.ts`, so a path that does not exist fails the type-check. |
| WEB-35 | The navigation (`navigation`) lists the entries and order that `01-product.md` gives for each area, with icons from `10-interface.md`. The sidebar shows an item when the session meets its `requires`; it never shows an item whose page would answer "not found". |
| WEB-36 | `notificationHref` maps each notification target kind of `02-rules/notifications.md` (a typed `{ kind, id }` from the API, never a stored URL) to its canonical page. |
| WEB-37 | A unit test fails when a `page.tsx` under `src/app/(app)` has no entry in `routes`, when an entry in `routes` has no `page.tsx`, or when a navigation item points at a route that is not in `routes`. The web platform package creates a placeholder `page.tsx` for every route of §6.2 so the test is green from the start; each module package replaces its placeholders. |

### 6.9 Errors, not found and loading

| ID | Requirement |
|---|---|
| WEB-38 | `(app)/error.tsx` is the error boundary of the application: inside the shell it shows a short message, the trace id when the error is an `ApiError`, a "Try again" action that resets the boundary and a link home. `global-error.tsx` is the last resort for errors in the root layout. Neither shows a stack trace or an exception message. |
| WEB-39 | `(app)/not-found.tsx` renders "page not found" inside the shell with a link home; it is what the area guards (WEB-02) and canonical record pages (WEB-04) show. The root `not-found.tsx` serves unknown public URLs. |
| WEB-40 | Every top-level route folder of an area (the folder directly below its guard, such as `admin/companies`) has a one-line `loading.tsx` that re-exports the shared `PageSkeleton`, which shows the content skeleton while the segment loads (the employee home re-exports its own view instead, which draws itself with placeholders, UI-42); its nested folders (`new`, `[id]`, `[id]/edit`) are covered by it and add none. There is no `(app)/loading.tsx`: a boundary above the guards starts streaming before a guard calls `notFound()`, so a refused area would answer `200` instead of `404` (WEB-02, WEB-39). A package that adds a top-level route folder adds its `loading.tsx`. Inside a page, a list or record in its pending state shows the skeleton of `DataTable` or of the record, never a blank area or a spinner over the whole page. |
| WEB-41 | A failed query is shown in place by the shared error state (message, trace id, retry) rather than thrown to the boundary. On a canonical record page an API 404 calls `notFound()`; a 403 shows the shared "no access" state. A failed mutation outside a form shows `notify.error` with the API's `detail` or `title` and the trace id for a 5xx. Loading, empty, error and success states of every page follow `10-interface.md`. |

### 6.10 Environment and formatting

| ID | Requirement |
|---|---|
| WEB-42 | `src/lib/env.ts` is the only reader of `process.env` inside `src/`. It validates with zod at start and exports typed values. The web app has no `NEXT_PUBLIC_*` variables: nothing about the environment is shipped to the browser. The variables are listed in `08-self-hosting.md`. |
| WEB-43 | Dates, times and money are formatted only by `src/lib/format.ts`, with `Intl` in the `en-US` locale, the organization's time zone and the organization's currency from the session. Components never call `toLocaleString` or format dates themselves. |

## 7. Worked example: the Departments page on the web

This matches the API example of §4 and is the reference every module page copies. The shared components (`Page`, `PageHeader`, `DataTable`, `FormDialog`, `Field`, `ConfirmDialog`, `notify`) and their variants are fixed by `10-interface.md`; their exact props are recorded by the web platform package, and the calls below show how a feature uses them.

Files:

```
apps/web/src/app/(app)/admin/departments/page.tsx
apps/web/src/features/organization/schemas.ts
apps/web/src/features/organization/schemas.test.ts
apps/web/src/features/organization/hooks/use-invalidate-departments.ts
apps/web/src/features/organization/hooks/use-invalidate-departments.test.tsx
apps/web/src/features/organization/components/departments-page.tsx
apps/web/src/features/organization/components/department-form-dialog.tsx
apps/web/src/features/organization/components/delete-department-dialog.tsx
apps/web/src/features/organization/components/delete-department-dialog.test.tsx
```

**Page** (`app/(app)/admin/departments/page.tsx`). Thin: a title and one feature component. The `admin/layout.tsx` guard already applies.

```tsx
import type { Metadata } from "next";
import { DepartmentsPage } from "@/features/organization/components/departments-page";

export const metadata: Metadata = { title: "Departments" };

export default function Page() {
  return <DepartmentsPage />;
}
```

**Schema** (`features/organization/schemas.ts`). Typed against the generated request, so an API change breaks this file's type-check.

```ts
import { z } from "zod";
import type { CreateDepartmentRequest } from "@/lib/api/generated/model";

// The API's limits (02-rules/organization.md ORG-20), repeated for early feedback; the API stays
// the authority. Typed against the generated request, so an API change breaks this file.
export const departmentSchema = z.object({
  name: z.string().trim().min(1, "Enter a name.").max(100, "Use 100 characters or fewer."),
  description: z.string().trim().max(500, "Use 500 characters or fewer."),
}) satisfies z.ZodType<CreateDepartmentRequest>;

export type DepartmentFormValues = z.infer<typeof departmentSchema>;
```

**Invalidation** (`features/organization/hooks/use-invalidate-departments.ts`). One place says which queries a department change affects; given a department's id, it also refreshes that department's own query, which the list key does not reach (WEB-18). Its test seeds a query client and checks which queries are invalidated.

```ts
import { useQueryClient } from "@tanstack/react-query";
import {
  getGetDepartmentQueryKey,
  getListDepartmentOptionsQueryKey,
  getListDepartmentsQueryKey,
} from "@/lib/api/generated/organization/organization";

// Every department change refreshes the same queries: each page and search of the list, and the
// options of every department picker (WEB-18). A change to one department also refreshes that
// department's own query; its key is the record's path, so the list key's prefix does not reach it.
export function useInvalidateDepartments(id?: string) {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: getListDepartmentsQueryKey() }),
      queryClient.invalidateQueries({ queryKey: getListDepartmentOptionsQueryKey() }),
      ...(id === undefined
        ? []
        : [queryClient.invalidateQueries({ queryKey: getGetDepartmentQueryKey(id) })]),
    ]);
}
```

**List page** (`features/organization/components/departments-page.tsx`). URL state, the generated hook, the shared table, and dialogs held in component state.

```tsx
"use client";

import { useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { Button } from "@/components/ui/button";
import type { ListDepartmentsItem } from "@/lib/api/generated/model";
import { useListDepartments } from "@/lib/api/generated/organization/organization";
import { DeleteDepartmentDialog } from "./delete-department-dialog";
import { DepartmentFormDialog } from "./department-form-dialog";

const columns: DataTableColumn<ListDepartmentsItem>[] = [
  { id: "name", header: "Name", sortKey: "name", cell: (d) => d.name },
  { id: "description", header: "Description", cell: (d) => d.description },
  { id: "people", header: "People", align: "end", cell: (d) => d.peopleCount },
];

// The departments of the organization (02-rules/organization.md ORG-20 to ORG-25). The page is
// in the Organization area, so every person who can open it is an Admin and the actions need no
// `can` flags (API-25).
export function DepartmentsPage() {
  const table = useTableState({ defaultSort: "name" });
  const departments = useListDepartments(table.params);
  const [editing, setEditing] = useState<ListDepartmentsItem | "new" | null>(null);
  const [deleting, setDeleting] = useState<ListDepartmentsItem | null>(null);

  const addButton = <Button onClick={() => setEditing("new")}>Add department</Button>;

  return (
    <Page>
      <PageHeader title="Departments" actions={addButton} />
      <DataTable
        columns={columns}
        query={departments}
        table={table}
        searchLabel="Search departments"
        emptyState={{ title: "No departments yet", action: addButton }}
        rowActions={(d) => [
          { label: "Edit", onSelect: () => setEditing(d) },
          { label: "Delete", onSelect: () => setDeleting(d), destructive: true },
        ]}
      />
      {editing !== null && (
        <DepartmentFormDialog
          department={editing === "new" ? null : editing}
          onClose={() => setEditing(null)}
        />
      )}
      {deleting !== null && (
        <DeleteDepartmentDialog department={deleting} onClose={() => setDeleting(null)} />
      )}
    </Page>
  );
}
```

The page sits in the Organization area, so the actions need no `can` flags: every person who can open it is an Admin. A page in the Me area that shows actions on records renders them from the `can` object of each record instead (API-25).

**Form** (`features/organization/components/department-form-dialog.tsx`). The list page mounts it only while it is open, so `useForm` takes the chosen department's values each time.

```tsx
"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import type { ListDepartmentsItem } from "@/lib/api/generated/model";
import {
  useCreateDepartment,
  useUpdateDepartment,
} from "@/lib/api/generated/organization/organization";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateDepartments } from "../hooks/use-invalidate-departments";
import { type DepartmentFormValues, departmentSchema } from "../schemas";

type DepartmentFormDialogProps = {
  department: ListDepartmentsItem | null;
  onClose: () => void;
};

// Adds a department, or edits one when `department` is given (UI-45: a short form in a dialog).
export function DepartmentFormDialog({ department, onClose }: DepartmentFormDialogProps) {
  const invalidate = useInvalidateDepartments(department?.id);
  const create = useCreateDepartment({ mutation: { onSuccess: invalidate } });
  const update = useUpdateDepartment({ mutation: { onSuccess: invalidate } });
  const form = useForm<DepartmentFormValues>({
    resolver: zodResolver(departmentSchema),
    defaultValues: { name: department?.name ?? "", description: department?.description ?? "" },
  });

  async function submit(values: DepartmentFormValues) {
    try {
      if (department) {
        await update.mutateAsync({ id: department.id, data: values });
      } else {
        await create.mutateAsync({ data: values });
      }
      notify.success(department ? "Department saved." : "Department added.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error); // common.conflict lands on the "name" field
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={department ? "Edit department" : "Add department"}
      form={form}
      onSubmit={submit}
      submitLabel={department ? "Save" : "Add department"}
    >
      <Field variant="text" control={form.control} name="name" label="Name" required />
      <Field variant="textarea" control={form.control} name="description" label="Description" />
    </FormDialog>
  );
}
```

**Delete** (`features/organization/components/delete-department-dialog.tsx`). Deleting a department is irreversible, so `ConfirmDialog` in its `typed` variant asks for the department's name. A refusal because the department is in use is shown inside the dialog as the sentence `problemMessage` builds from `references` (WEB-27). `ConfirmDialog` closes itself once `onConfirm` resolves, so `onConfirm` does not call `onClose`; a component test checks that it closes once.

```tsx
"use client";

import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { notify } from "@/components/shared/notify";
import type { ListDepartmentsItem } from "@/lib/api/generated/model";
import { useDeleteDepartment } from "@/lib/api/generated/organization/organization";
import { problemMessage } from "@/lib/api/problem";
import { useInvalidateDepartments } from "../hooks/use-invalidate-departments";

type DeleteDepartmentDialogProps = { department: ListDepartmentsItem; onClose: () => void };

// Deleting is permanent, so the person types the department's name (X-33, UI-29). A refusal
// because the department is in use stays in the dialog as the sentence of X-32.
export function DeleteDepartmentDialog({ department, onClose }: DeleteDepartmentDialogProps) {
  const invalidate = useInvalidateDepartments(department.id);
  const remove = useDeleteDepartment({ mutation: { onSuccess: invalidate } });

  return (
    <ConfirmDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Delete department ${department.name}?`}
      description="This cannot be undone."
      confirmLabel="Delete department"
      variant="typed"
      recordName={department.name}
      pending={remove.isPending}
      error={remove.error === null ? undefined : problemMessage(remove.error, "department")}
      onConfirm={async () => {
        await remove.mutateAsync({ id: department.id });
        // ConfirmDialog closes itself once this resolves.
        notify.success("Department deleted.");
      }}
    />
  );
}
```

**Test** (`features/organization/schemas.test.ts`). Component tests are kept for components with logic (`07-testing.md`); a page like this one is covered by the schema test, the API tests and the end-to-end journeys.

```ts
import { describe, expect, it } from "vitest";
import { departmentSchema } from "./schemas";

describe("departmentSchema", () => {
  it("ORG-20 trims the name", () => {
    expect(departmentSchema.parse({ name: "  Research ", description: "" }).name).toBe("Research");
  });

  it("ORG-20 rejects a name of only spaces", () => {
    expect(departmentSchema.safeParse({ name: "   ", description: "" }).success).toBe(false);
  });

  it("ORG-20 rejects a description over 500 characters", () => {
    const description = "a".repeat(501);
    expect(departmentSchema.safeParse({ name: "Research", description }).success).toBe(false);
  });
});
```

## 8. Naming conventions

| Thing | Convention | Example |
|---|---|---|
| C# namespaces | file-scoped; follow the folder | `Tenure.Api.Features.Organization.Departments` |
| C# types | PascalCase; `sealed` unless designed for inheritance; records for requests and responses; one top-level type per file, named like the file, except a module's test data files `AccessMatrix.cs` and `SweepMap.cs`, which hold `<Module>AccessMatrix` and `<Module>SweepMap` (WP-104) | `DepartmentResponse` in `DepartmentResponse.cs` |
| Use-case class and file | verb plus noun, singular for one record, plural for a list | `CreateDepartment`, `ListDepartments`, `ApproveLeaveRequest` |
| Use-case members | `Request`, `Response` or `Item` (nested records), `Map`, `Handle` | `ListDepartments.Item` |
| Shared response record | `<Noun>Response` beside the use cases that share it | `DepartmentResponse` |
| Entities | singular nouns from the glossary | `Employee`, `LeaveRequest` (never `User` for a person, never `Tenant`) |
| Entity configuration | `<Entity>Configuration` | `DepartmentConfiguration` |
| Module files | `<Module>Endpoints`, `<Module>Rules`, `<Module>Errors`, `<Module>DemoSeed`, `<Module>DailyTask` | `LeaveRules` |
| Async methods | `Async` suffix, except a use case's `Handle` | `RequireAsync` |
| Policies | `Policies.<Name>` | `Policies.Admin` (names in `04-security.md`) |
| Error codes | `<prefix>.<snake_case_reason>`; the prefix is `common` or a module name (API-16) | `leave.insufficient_balance`, `common.not_found` |
| Tables, columns | snake_case; tables plural | `leave_requests.start_date` |
| Keys, indexes and constraints | as `03-data-model.md` DM-3: `pk_<table>`, `fk_<table>_<referenced table>_<column>`, `ix_<table>_<columns>`, `ux_<table>_<columns>`, `ck_<table>_<rule>` | `fk_leave_requests_employees_employee_id`, `ux_departments_organization_id_name` |
| Routes | `/api/v1/<plural-kebab-noun>[/{id}][/<verb>]` | `POST /api/v1/leave-requests/{id}/approve` |
| Query parameters, JSON properties | camelCase | `pageSize`, `departmentId` |
| Enum values on the wire | camelCase strings | `paidOut` |
| Operation ids | the use-case class name | `ListDepartments` |
| Generated hooks (from the operation id) | `use<OperationId>`, `get<OperationId>QueryKey`, `get<OperationId>QueryOptions` | `useListDepartments` |
| Web files and folders | kebab-case | `department-form-dialog.tsx` |
| React components | PascalCase named exports, one exported component per file, named like the file | `DepartmentFormDialog` |
| Hooks | file `use-<name>.ts`, export `use<Name>` | `use-invalidate-departments.ts` |
| Zod schemas | `<thing>Schema`; inferred type `<Thing>FormValues` | `departmentSchema`, `DepartmentFormValues` |
| Tests | C#: `<Subject>Tests` with sentence-like method names; TypeScript: `<file>.test.ts(x)` beside the file | `DepartmentsEndpointsTests`, `schemas.test.ts` |
| Environment variables | API: `Tenure__<Section>__<Key>`; web: plain upper snake case, never `NEXT_PUBLIC_` | `Tenure__Email__Host`, `API_INTERNAL_URL` |
| User-facing words | as the glossary and `01-product.md` fix them: Organization, Employee, Admin, "End employment", Compensation | — |

| ID | Requirement |
|---|---|
| ARCH-10 | Names follow the table above in both stacks. Domain words come from `GLOSSARY.md`; a concept has one name in code, routes, the interface and the specification. |

## 9. Shared things and change control

Most of the code is owned by one work package at a time ([`11-work-packages.md`](11-work-packages.md)). A few files are used by everyone. This section says who may change them, so parallel work does not collide.

**The integrator** is the role that merges finished work packages into the main branch, one at a time, and that owns the shared files after the foundation has landed. It is a role, not a work package; it may be held by any person or agent the owner chooses.

| ID | Requirement |
|---|---|
| ARCH-20 | A work package edits only the paths it owns (listed in `11-work-packages.md`). It may read anything. |
| ARCH-21 | After the foundation packages land, these are changed only by the integrator, on a written request from a package: `package.json` files, the lock files (`pnpm-lock.yaml`, `packages.lock.json`), `Directory.Packages.props`, `Directory.Build.props`, `BannedSymbols.txt`, `global.json`, `.node-version`, `Tenure.slnx`, the lint, format, hook and commit-message configuration, `next.config.ts`, `orval.config.ts`, the three `AGENTS.md` files and the three `CLAUDE.md` files, `Program.cs`, everything under `apps/api/src/Tenure.Api/Common/`, the test `Support/` and `Architecture/` folders, `src/lib/`, `src/components/` (except module stubs handed over under WEB-33), `src/app/layout.tsx`, `src/app/(app)/layout.tsx`, the area guard layouts, `globals.css`, and the route and prefix tables of this chapter, its fixed-endpoint table (API-77) and its error catalogue (§3.5). |
| ARCH-22 | A work package does not add a dependency. It asks the integrator, with one line on why the platform cannot already do it; the integrator adds it with that line in the commit body, or declines. |
| ARCH-23 | After the schema package lands, the mapped shape of an entity (its properties, keys, indexes, relations and constraints) is changed only by the integrator, together with the regenerated migration (API-32). A module package may add methods and unmapped members to its own entities. The pending-model-changes check makes a shape change without a migration fail (API-33). |
| ARCH-24 | The generated contract files (`contracts/openapi.json`, `apps/web/src/lib/api/generated/**`) belong to no package. Every package that changes the API regenerates and commits them in the same commit as the change; conflicts are resolved by regenerating, never by hand (API-74). |
| ARCH-25 | The specification is changed only with the owner's approval. A package that finds a rule missing, unclear or contradictory stops work on that rule and asks, rather than inventing one; it may continue with the rest of its scope. |
| ARCH-26 | A file created by one package as a stub for another (the placeholder pages of WEB-37, the shell slot components of WEB-33, the Departments files handed from the reference slice to the Organization package) changes owner at the moment stated in `11-work-packages.md`. The receiving package keeps the stub's path, exported name and props. |

## 10. Open points

1. **Exact Orval option names.** The Orval configuration in §5.6 is an outline built from a verified run of the generator under TypeScript 7; option names such as `includeHttpResponseReturnType` and the mutation variable shapes (`{ id, data }`) must be confirmed against the pinned version by the foundation package. Recommendation: the foundation package records the confirmed file and a sample of the generated Departments client in `docs/development.md`, and corrects §5.6 through the integrator if anything differs.
2. **The landing page's design.** Who sees `/` and where it leads are settled (WEB-05, WEB-10); its present design is `10-interface.md` UI-78 (D84). Recommendation: keep the route and the "Try demo" and "Continue current demo" actions stable when it changes.
