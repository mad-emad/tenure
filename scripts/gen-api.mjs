// pnpm gen:api: build the API (which writes contracts/openapi.json), regenerate the web client
// with Orval, then rewrite the permission golden file by running its test in update mode
// (06-tooling.md TOOL-42, 07-testing.md TEST-24). --client-only skips the golden file.
import { testProject } from "./lib/dev-db.mjs";
import { runOrExit } from "./lib/proc.mjs";

await runOrExit("dotnet build Tenure.slnx --nologo -v q");
await runOrExit("pnpm --filter web gen");
if (!process.argv.includes("--client-only")) {
  await runOrExit(
    `dotnet test --project ${testProject} --no-build --filter-namespace "*Architecture*"`,
    {
      env: { TENURE_UPDATE_GOLDEN: "1" },
    },
  );
}
