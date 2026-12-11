// pnpm gen:api: build the API (which writes contracts/openapi.json), regenerate the web client
// with Orval, then rewrite the permission golden file by running its test in update mode
// (06-tooling.md TOOL-42, 07-testing.md TEST-24).
//
// --client-only (pnpm verify, step 6a) only regenerates the client from the contract that step 4
// already wrote: it neither builds nor runs tests, because the API tests run beside it and a
// build would overwrite the assemblies they hold open.
import { clearOpenApiCache, testProject } from "./lib/dev-db.mjs";
import { runOrExit } from "./lib/proc.mjs";

const clientOnly = process.argv.includes("--client-only");
if (!clientOnly) {
  clearOpenApiCache();
  await runOrExit("dotnet build Tenure.slnx --nologo -v q");
}
await runOrExit("pnpm --filter web gen");
if (!clientOnly) {
  await runOrExit(
    `dotnet test --project ${testProject} --no-build --filter-class "Tenure.Api.Tests.Architecture.PermissionGoldenTests"`,
    {
      env: { TENURE_UPDATE_GOLDEN: "1" },
    },
  );
}
