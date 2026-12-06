// The contract drift check of 05-architecture.md API-74 (06-tooling.md TOOL-40 step 6a): the
// contract and the generated client must be exactly what is committed, with no untracked files.
import { capture, run } from "./lib/proc.mjs";

const paths = "contracts/ apps/web/src/lib/api/generated/";
const diff = await run(`git diff --exit-code --stat -- ${paths}`);
const status = capture(`git status --porcelain -- ${paths}`).trim();
if (diff !== 0 || status !== "") {
  if (status !== "") console.error(status);
  console.error(
    "drift: contracts/ or the generated client differ from the commit. Run `pnpm gen:api` and commit the result with the API change.",
  );
  process.exit(1);
}
console.log("drift: contract and generated client match the commit.");
