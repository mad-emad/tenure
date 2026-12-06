// The local development database of compose.dev.yaml: 127.0.0.1 only, trust authentication, so
// the connection has no password (05-architecture.md API-48).
export const devConnectionString = "Host=127.0.0.1;Port=5432;Database=tenure;Username=postgres";

export const apiProject = "apps/api/src/Tenure.Api";
export const testProject = "apps/api/tests/Tenure.Api.Tests";

/** Parses an Npgsql connection string into lower-case keys. */
export function parseConnectionString(value) {
  return Object.fromEntries(
    value
      .split(";")
      .map((part) => part.split("="))
      .filter(([key, rest]) => key && rest !== undefined)
      .map(([key, ...rest]) => [key.trim().toLowerCase(), rest.join("=").trim()]),
  );
}
