// pnpm test:web -- <args>: Vitest in apps/web with arguments passed through, for example
// `related --run apps/web/src/lib/env.ts`. Paths may be given from the repository root.
import { passedArguments, quote, run } from "./lib/proc.mjs";

const args = passedArguments().map((arg) => arg.replace(/^apps[\\/]web[\\/]/, ""));
const vitestArgs = args.length === 0 ? ["run"] : args;
process.exit(await run(`pnpm --filter web exec vitest ${vitestArgs.map(quote).join(" ")}`));
