// pnpm gen:api: build the API (which writes contracts/openapi.json), regenerate the web client
// with Orval, then rewrite the permission golden file by running its test in update mode
// (06-tooling.md TOOL-42, 07-testing.md TEST-24). --client-only skips the golden file.
import { rmSync } from "node:fs";
import { join } from "node:path";
import { apiProject, testProject } from "./lib/dev-db.mjs";
import { repoRoot, runOrExit } from "./lib/proc.mjs";

// The document is written only when the assembly is newer than this cache file, so an
// up-to-date build would leave a deleted or hand-edited contract as it is. Removing the cache
// makes every run write the document again.
rmSync(join(repoRoot, apiProject, "obj", "Tenure.Api.OpenApiFiles.cache"), { force: true });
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
