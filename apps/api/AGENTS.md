# API rules (apps/api)

Read the root `AGENTS.md` first. This file adds what is specific to the API.

## Shape

- One project, `src/Tenure.Api`. Minimal APIs with typed results. Each module is a folder
  under `Features/` with the anatomy in `docs/spec/05-architecture.md`; copy the Departments
  module.
- Not used here, so do not introduce them: a mediator, repositories, a mapping library, a
  validation library, generic soft delete, a cache, raw SQL built from strings, a second
  project. They each add a layer this application does not need.
- `Common/` holds cross-cutting code and no business rules. It is owned by the foundation
  package; ask before changing it.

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
- You may add behaviour (methods) to your module's entities. You may not change their mapped
  shape; that is the integrator's (pending-model-changes check).
- Log through `ILogger<T>` with structured values; never log a password, a token, a reset
  link or pay data.

## Tests

- One organization per test, created through the test builders; never share rows between
  tests and never reset the database, so tests run in parallel.
- For every endpoint you add: the happy path, each rule violation with its error code, each
  permission boundary from `docs/spec/04-security.md`, and a call from another organization
  that must return 404.
- For every state transition you add: each allowed transition, each refused one, and
  "nobody approves their own request" where it applies.
- Calculations get table-driven unit tests that include the worked examples of your module's
  rules chapter.
- Run your module's tests with
  `pnpm test:api -- --filter-namespace "*Features.<Module>*"`.

## Recipes

Copy the Departments slice: `src/Tenure.Api/Features/Organization/Departments/` and its tests in
`tests/Tenure.Api.Tests/Features/Organization/`. The root `AGENTS.md` lists every file of a slice.

- **Add an endpoint:**
  1. Create `Features/<Module>/<Aggregate>/<VerbNoun>.cs`, one static class per endpoint, like
     `CreateDepartment.cs`: a nested `Request` record with data annotations, a `Map` method that
     returns `group.Map<Verb>(...).WithName(nameof(<VerbNoun>)).RequireAuthorization(Policies.<Policy>)`,
     and an `internal static async Task<Results<...>> Handle(...)` that takes the
     `CancellationToken` last and returns `TypedResults`. Declare each failure status the
     handler raises by throwing with `.ProducesProblem(StatusCodes.Status409Conflict)` (or 422),
     like `CreateDepartment.cs`; the contract adds 400, 401, 403, 415, 429 and 500 from the
     endpoint's shape, and every failure is a `ProblemDetails` body (`ProblemResponses.cs`).
  2. A list endpoint takes `[AsParameters] PagedRequest`, declares its `SortKeys<T>`, and ends
     with `WhereSearch`, `SortBy` and `ToPagedResponseAsync` (`ListDepartments.cs`). A picker
     list is a separate `/options` endpoint (`ListDepartmentOptions.cs`).
  3. Throw `DomainException` for a broken rule: `DomainException.Taken("<field>")` for a taken
     unique value, `DomainException.InUse(EntityReferences.Of(...))` for a refused delete, or
     `new DomainException(<Module>Errors.<Code>)` for a rule of your module. Record the change with `IActivityLog.Record(...)` before the
     one `SaveChangesAsync`.
  4. Call its `Map` in `<Module>Endpoints.cs` inside the right `app.MapApiGroup(...)` group;
     a new module's `<Module>Endpoints` implements `IEndpointGroup` and is found on start-up.
  5. Add tests to `<Aggregate>EndpointsTests.cs` (`[Trait("Kind", "Integration")]`, the
     `TestHost` from the constructor, `TestOrganization.CreateAsync`, `AuthedClient.ForAsync`,
     `Problems.AssertAsync` for each error code); put new test data helpers in
     `<Entity>Builders.cs` as extension methods on `TestOrganization`.
  6. Add its rows to `<Module>AccessMatrix` in `AccessMatrix.cs` and the entity behind each new
     id in a route or request member to `<Module>SweepMap` in `SweepMap.cs`.
  7. Run `pnpm gen:api` and commit `contracts/openapi.json`, `apps/web/src/lib/api/generated/`
     and `tests/Tenure.Api.Tests/Architecture/permissions.golden.txt`; then run
     `pnpm test:api -- --filter-namespace "*Features.<Module>*" --filter-namespace "*Architecture*"`
     and `pnpm check`.
- **Add demo data:** in `<Module>DemoSeed.cs`, an `IDemoSeed` registered in
  `<Module>Endpoints.AddServices`; add the rows and `context.Register("<entity>:<slug>", id)`
  each one other seeds refer to, and test the result in `<Module>DemoSeedTests.cs`.
- **Ask for a schema change:** never edit a `*Configuration.cs`, the model snapshot or a
  migration. In your report's requests to the integrator, name the entity, the column, key,
  index or mapping, and one line on why; until it lands, add only entity methods.
- **Ask for a change to `Common/` or a dependency:** write the file in `Common/` (or the package)
  and one line on why the existing code cannot do it, in the same requests section.

## Never

- `IgnoreQueryFilters`, `DateTime.UtcNow`, `Console` (outside `Common/Hosting/ConsoleOutput.cs`),
  `.Result`, `.Wait()`, `ExecuteSqlRaw`, `new HttpClient()`, `Environment.GetEnvironmentVariable`
  (all banned; the build fails).
- A new migration, a new project, or an edit to `Directory.Packages.props` or
  `Directory.Build.props`.
