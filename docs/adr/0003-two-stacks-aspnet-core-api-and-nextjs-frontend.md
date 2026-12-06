# Two stacks: an ASP.NET Core API and a Next.js frontend

Tenure has a C# API on ASP.NET Core with EF Core and PostgreSQL, and a TypeScript frontend on Next.js, in one repository. We considered a single TypeScript stack, either with a separate API or as a full-stack Next.js app, and decided against it: business rules and persistence live in a strongly typed API, and a typed contract between two real stacks is closer to how most teams ship than a single-language project.

## Consequences

The repository carries two toolchains (dotnet and Node), and every check has to cover both. The API contract is the seam between them, so the two sides must not be able to drift apart silently.
