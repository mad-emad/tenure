// pnpm verify: the full gate (06-tooling.md TOOL-40). Steps 1-4 run in order; then the API lane
// and the web lane run side by side. Each step prints its name and duration; the first failure
// stops everything still running and the command exits non-zero. A step's output is shown only
// when it fails, so parallel steps do not interleave.
import { spawn } from "node:child_process";
import { clearOpenApiCache } from "./lib/dev-db.mjs";
import { repoRoot, seconds } from "./lib/proc.mjs";

const running = new Set();
let failed = false;

function step(name, commands) {
  return async () => {
    const start = performance.now();
    for (const command of commands) {
      if (failed) return;
      const { code, output } = await capture(command);
      if (code !== 0) {
        if (!failed) {
          failed = true;
          for (const child of running) child.kill();
          console.error(`✖ ${name} (${seconds(start)} s): ${command}\n${output}`);
        }
        return;
      }
    }
    console.log(`✔ ${name} (${seconds(start)} s)`);
  };
}

function capture(command) {
  return new Promise((resolve) => {
    const child = spawn(command, {
      cwd: repoRoot,
      shell: true,
      env: { ...process.env, FORCE_COLOR: "0" },
    });
    running.add(child);
    let output = "";
    child.stdout.on("data", (chunk) => (output += chunk));
    child.stderr.on("data", (chunk) => (output += chunk));
    child.on("exit", (code) => {
      running.delete(child);
      resolve({ code: code ?? 1, output });
    });
  });
}

const serial =
  (...steps) =>
  async () => {
    for (const run of steps) {
      if (failed) return;
      await run();
    }
  };
const parallel =
  (...steps) =>
  async () => {
    await Promise.all(steps.map((run) => run()));
  };

const total = performance.now();
await serial(
  step("1 Lockfiles", [
    "pnpm install --frozen-lockfile",
    "dotnet restore Tenure.slnx --locked-mode",
  ]),
  step("2 Format", ["pnpm exec oxfmt --check .", "dotnet csharpier check ."]),
  step("3 Deny-list", ["node scripts/deny-list.mjs --tree"]),
  // Step 4 must write the contract from this build, because step 6a only reads it.
  async () => clearOpenApiCache(),
  step("4 API build", ["dotnet build Tenure.slnx --no-restore"]),
  parallel(
    serial(
      step("5a API tests", ["dotnet test --solution Tenure.slnx --no-build"]),
      step("5b Pending model changes", [
        "dotnet ef migrations has-pending-model-changes --no-build --project apps/api/src/Tenure.Api",
      ]),
    ),
    serial(
      step("6a Client and drift", ["pnpm gen:api --client-only", "node scripts/drift.mjs"]),
      parallel(
        step("6b Type-check", ["pnpm typecheck"]),
        step("6c Lint", ["pnpm lint"]),
        step("6d Web tests", ["pnpm test:web"]),
        step("6e Dead code", ["pnpm knip"]),
      ),
    ),
  ),
)();

console.log(`${failed ? "✖ verify failed" : "✔ verify passed"} in ${seconds(total)} s`);
process.exit(failed ? 1 : 0);
