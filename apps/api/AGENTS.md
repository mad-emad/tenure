# API rules (apps/api)

Read the root `AGENTS.md` first. This file adds what is specific to the API.

## Shape

- One project, `src/Tenure.Api`. Minimal APIs with typed results. Each module is a folder
  under `Features/` with the anatomy in `docs/spec/05-architecture.md`; copy the Departments
  module.
- Not used here, so do not introduce them: a mediator, repositories, a mapping library, a
  validation library, generic soft delete, a cache, raw SQL built from strings, a second
  project. They each add a layer this application does not need.
- `Common/` holds cross-cutting code and no business rules. Every module depends on it, so a
  change there says why in its commit and is reviewed with care.

## Writing a use case

- Validate shape with data annotations on the request record; check business rules in the
  handler or the entity method, because cross-field rules need data the validator does not
  have.
- A broken rule throws `DomainException` with a code from your module's `<Module>Errors.cs`;
  the status code (409 or 422) is fixed there, never chosen at the throw site.
- Always accept and pass on the `CancellationToken`, so a cancelled request stops its work
  (analyzer).
- Types: `DateOnly` for dates, `DateTimeOffset` in UTC for instants, `TimeOnly` for times of
  day, string enums on the wire. Read the clock only from `TimeProvider` (banned API).
- Resolve every id the request refers to through the filtered context before storing it, and
  check ownership in the same query that loads the row, so an id from another organization is
  "not found", never "forbidden".
- A state change, its audit entry and its notification are saved in one `SaveChanges` call,
  so they cannot disagree.
- A change to an entity's mapped shape comes with a new migration in the same commit (root
  `AGENTS.md` rule 10; pending-model-changes check).
- Log through `ILogger<T>` with structured values; never log a password, a token, a reset
  link or pay data.

## Tests

- One organization per test, created through the test builders; never share rows between
  tests and never reset the database, so tests run in parallel.
- For every endpoint you add: the happy path, each rule violation with its error code, and each
  permission boundary from `docs/spec/04-security.md`. Another organization's id needs no test of
  its own: the sweep covers every route (D75).
- For every state transition you add: each allowed transition, each refused one, and
  "nobody approves their own request" where it applies.
- Calculations get table-driven unit tests that include the worked examples of your module's
  rules chapter.
- Run your module's tests with
  `pnpm test:api -- --filter-namespace "*Features.<Module>*"`.

## Recipes

Copy the Departments slice: `src/Tenure.Api/Features/Organization/Departments/` and its tests in
`tests/Tenure.Api.Tests/Features/Organization/`. The root `AGENTS.md` lists every file of a module.

- **Add an endpoint:**
  1. Create `Features/<Module>/<Aggregate>/<VerbNoun>.cs`, one static class per endpoint, like
     `CreateDepartment.cs`: a nested `Request` record with data annotations, a `Map` method that
     returns `group.Map<Verb>(...).WithName(nameof(<VerbNoun>)).RequireAuthorization(Policies.<Policy>)`,
     and an `internal static async Task<...> Handle(...)` that takes the `CancellationToken` last
     and returns `TypedResults`. Declare each failure status the handler raises by throwing with
     `.ProducesProblem(StatusCodes.Status404NotFound)` (or 409, 422), like `UpdateDepartment.cs`;
     the contract adds 400, 401, 403, 413, 415, 429 and 500 from the endpoint's shape, and every
     failure is a `ProblemDetails` body (`ProblemResponses.cs`).
  2. Every text property of a request record cleans itself, so validation sees the cleaned value
     (X-80): `public required string Name { get; init => field = TextInput.Clean(value); }`
     (`Common/Endpoints/TextInput.cs`). Never on a password. The handler does not trim again.
  3. Bodies are limited to 1 MB. Mark a file upload endpoint with `.AcceptsUpload()` and the
     employee import with `.AcceptsEmployeeImport()` (`Common/Endpoints/RequestBodyLimits.cs`);
     every other endpoint keeps 1 MB and answers 413 `common.payload_too_large` past it.
     A body of a type the endpoint does not accept answers 415 `common.unsupported_media_type`;
     the permission matrix sends an upload endpoint a small multipart body, so it needs no change.
  4. Load a route id with `db.RequireAsync<T>(id, ct)` (404), like `UpdateDepartment.cs`, and a
     body id with `db.RequireReferenceAsync<T>(id, "<field>", ct)` or `RequireReferencesAsync`
     (422 `common.invalid_reference`). A read that projects filters by id and returns
     `TypedResults.NotFound()`, like `GetDepartment.cs`.
  5. A list endpoint takes `[AsParameters] PagedRequest`, declares its `SortKeys<T>`, ends with
     `WhereSearch`, `SortBy` and `ToPagedResponseAsync`, and says what `q` searches with
     ``.WithDescription("`q` searches the <fields>.")`` (`ListDepartments.cs`, API-59). A
     picker list is a separate `/options` endpoint (`ListDepartmentOptions.cs`).
  6. Throw `DomainException` for a broken rule: `DomainException.Taken("<field>")` for a taken
     unique value, `DomainException.InUse(EntityReferences.Of(...))` for a refused delete, or
     `new DomainException(<Module>Errors.<Code>)` for a rule of your module.
  7. Record the change with `activity.Record(ActivityAction.<Verb>, entity)` before the one
     `SaveChangesAsync`; an edit passes `new ActivityDetails(changes)` with one
     `FieldChange("<field>", old, new)` per changed field (`UpdateDepartment.cs`).
  8. Call its `Map` in `<Module>Endpoints.cs` inside the right `app.MapApiGroup(...)` group; a new
     module's `<Module>Endpoints` implements `IEndpointGroup` and is found on start-up.
  9. Add tests to `<Aggregate>EndpointsTests.cs` (`[Trait("Kind", "Integration")]`, the
     `TestHost` from the constructor, `TestOrganization.CreateAsync(await host.ApiAsync(), ct)`,
     `AuthedClient.ForAsync(person, ct)`, `Problems.AssertAsync(response, status, code)` for each
     error code); past 300 lines, split by use case (`ListDepartmentsTests.cs`,
     `DeleteDepartmentTests.cs`). Put new test data helpers in `<Entity>Builders.cs` as extension
     methods on `TestOrganization`. Write no test for another organization's id: the sweep of
     `04-security.md` covers every route (D75).
  10. Add its rows to `<Module>AccessMatrix` in `AccessMatrix.cs`. In `<Module>SweepMap`
      (`SweepMap.cs`), `Routes` maps the route up to its id parameter (`"/api/v1/departments"`,
      not `.../{id:guid}`) to the entity type, and `Members` maps a request member carrying ids
      (`"employeeId"`) to its type.
  11. Run `pnpm gen:api` and commit `contracts/openapi.json`, `apps/web/src/lib/api/generated/`
      and `tests/Tenure.Api.Tests/Architecture/permissions.golden.txt`; then run
      `pnpm test:api -- --filter-namespace "*Features.<Module>*" --filter-namespace "*Architecture*"`
      and `pnpm check`.
- **Add a rule or calculation:** a `public static` pure function in `<Module>Rules.cs` (API-09),
  with table-driven tests in `tests/Features/<Module>/<Module>RulesTests.cs`
  (`[Trait("Kind", "Unit")]`) that include the worked examples of the module's rules chapter.
- **Add a daily duty:** `<Module>DailyTask.cs`, a class implementing `IDailyTask`, registered in
  `<Module>Endpoints.AddServices`; it must change nothing when run twice for the same date
  (API-40). Test it by calling `RunAsync` inside the test organization, like
  `IdentityDailyTaskTests.cs`.
- **Implement a `Common/Contracts/` interface your module owns:** the class goes at the module
  root, named after the interface without the `I` (`OrganizationFactory.cs`), and is registered
  in `<Module>Endpoints.AddServices`.
- **Count the calls to another module's interface:** write `Fake<Name>.cs` in
  `tests/Features/<Module>/` and register it in your test class's own
  `new ApiFactory(await TestDatabase.SharedAsync(), configure: ...)`, like `FakeWaitingSteps.cs`
  in `WaitingStepsTests.cs`.
- **Add demo data:** in `<Module>DemoSeed.cs`, an `IDemoSeed` registered in
  `<Module>Endpoints.AddServices`, with the `Order` value of `Features/Demo/DemoSeedOrder.cs`
  (structure, then people, then their records; API-41); add the rows and
  `context.Register("<entity>:<slug>", id)` each one other seeds refer to, and test the result in
  `<Module>DemoSeedTests.cs`. After inserting seeded requests (`LeaveRequest`, `ExpenseRequest`,
  `Loan`, `ExitRequest`, etc.), backdate `CreatedAt` via
  `db.Entry(entity).Property(x => x.CreatedAt).CurrentValue` and save again (clamped
  `<= min(now, DecidedAt, CancelledAt, ...)`) so submission timestamps never follow later events
  (`SEED-06`, `X-06`; example: `LeaveDemoSeed.cs`).
- **Authorize file downloads (`IFileReadRule`, API-04, SEC-52):** implement `IFileReadRule`
  (`Common/Contracts/IFileReadRule.cs`) inside the owning feature module and register it in
  `<Module>Endpoints.AddServices` (example: `Features/Expenses/ExpenseReceiptFileReadRule.cs`).
  Never import a feature's non-Domain types inside `Common/Files/` (`ModuleBoundaryTests`).
- **Delete a record that owns files:** call `FileUploads.DeleteForOwnerAsync(<kind>, id, ct)` (or
  `DeleteForOwnersAsync` for cascaded children) before the save, and save with
  `FileUploads.SaveAsync(ct)`, which removes the uploaded bytes afterwards; a handler that commits
  its own transaction calls `RemoveReleasedBytesAsync` after the commit. Never delete `StoredFile`
  rows or bytes yourself.
- **Unique child names on bulk edit (`X-72`):** when editing child definitions constrained by a
  unique `(parent_id, name)` index (such as custom fields on a category or document type), run
  inside a transaction with `RowLocks.LockAsync<Parent>` and stage displaced names to temporary
  values before applying final names so swaps and cyclic renames succeed (example:
  `Features/Expenses/ExpenseCategories/ExpenseCategoryRequest.cs`).
- **Guard a state change in the entity:** each transition method first checks the state
  (`DomainException.StateChanged(Status)` unless Waiting) and, for a decision, that the decider is
  not the requester (AUTHZ-10), even though `Access.CanDecide` already checked both. Test every
  allowed and refused transition as unit theories, like `AttendanceCorrectionTests.cs`.
- **Name the field of a rule error:** `DomainException.ForField(<Module>Errors.<Code>,
  "<camelCaseField>")` when the rule is about one input; the 422 carries `field`.
- **A local date and time to an instant:** `OrgClock.ToInstant(date, time, zone)` (or
  `clock.ToInstant(date, time)`), never your own `TimeZoneInfo` arithmetic (SHF-11).
- **A waiting request's requester is leaving (PPL-83):** the list item and the detail carry
  `DateOnly? EmploymentEndsOn` from `RequestNotes.EmploymentEndsOn(access, requesterId,
  isWaiting, endDate)`, tested like
  `AttendanceCorrectionsEndpointsTests.Approvers_see_when_a_waiting_requester_s_employment_ends`.
- **A session-ending change (SEC-12):** an `Account` method that changes access rotates the
  security stamp itself; test that an old cookie then gets 401.
- **Demo dates:** `new DemoCalendar(context.Today)` (`Common/Contracts/DemoCalendar.cs`) for
  `WD±n`, holidays and "a working day on or after"; write no other holiday list (09-demo.md §1).
- **Mentions and account links:** `Mentions.IdsIn(text)` (`Common/Endpoints/Mentions.cs`);
  `AccountTokens.IssueAsync` and `AccountTokens.Link` (`Common/Auth/AccountTokens.cs`).
- **Filter by an enum:** take a plain C# enum from the query (nullable when optional), as a parameter
  or in an `[AsParameters]` record. The platform binds its camelCase value in any case, answers 400
  to anything else and lists the values in the contract (D78), so write no binding code. The web
  sends the generated constants (`ListAttendanceCorrectionsStatus.waiting`), never a typed string.
- **Add an export:** the endpoint takes `ExportFormat format` from the query (`csv` or `xlsx`) and
  writes through `Exporter`.
- **A platform test that needs an endpoint the application lacks:** map it with
  `new ApiFactory(await TestDatabase.SharedAsync(), endpoints: app => ...)` in a class fixture,
  like `FrameworkRejectionTests.cs`.
- **Error codes:** a module with no code in the catalogue of `05-architecture.md` §3.5 has no
  `<Module>Errors.cs`.
- **Change the schema:** change `docs/spec/03-data-model.md`, the entity and its
  `*Configuration.cs`, then run
  `dotnet ef migrations add <Name> --project apps/api/src/Tenure.Api --output-dir Common/Persistence/Migrations`
  and commit the migration and the updated model snapshot with them. Never edit `Initial` or a
  migration already in `main`.
- **Change `Common/` or add a dependency:** say in the commit body why the existing code cannot
  do it; a dependency is its own `build(deps)` commit (root `AGENTS.md` rule 11).

## Never

- `IgnoreQueryFilters`, `DateTime.UtcNow`, `Console` (outside `Common/Hosting/ConsoleOutput.cs`),
  `.Result`, `.Wait()`, `ExecuteSqlRaw`, `new HttpClient()`, `Environment.GetEnvironmentVariable`
  (all banned; the build fails).
- A new project, an edit to a migration already in `main`, or an edit to `Directory.Build.props`
  without a decision record; a `Directory.Packages.props` change only as root `AGENTS.md` rule
  11 says.
