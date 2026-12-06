// pnpm test:api -- <args>: the API tests, built incrementally first, with Microsoft Testing
// Platform arguments passed through (06-tooling.md TOOL-42, 07-testing.md TEST-43).
import { testProject } from "./lib/dev-db.mjs";
import { passedArguments, quote, run } from "./lib/proc.mjs";

const args = passedArguments().map(quote).join(" ");
process.exit(await run(`dotnet test --project ${testProject} ${args}`.trim()));
