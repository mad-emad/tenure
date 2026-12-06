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

## Never

- `IgnoreQueryFilters`, `DateTime.UtcNow`, `Console` (outside `Common/Hosting/ConsoleOutput.cs`),
  `.Result`, `.Wait()`, `ExecuteSqlRaw`, `new HttpClient()`, `Environment.GetEnvironmentVariable`
  (all banned; the build fails).
- A new migration, a new project, or an edit to `Directory.Packages.props` or
  `Directory.Build.props`.
