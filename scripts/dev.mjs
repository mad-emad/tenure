// pnpm dev (06-tooling.md TOOL-42): start compose.dev.yaml, apply migrations to the development
// database, then run the API with `dotnet watch` and the web app with `next dev` side by side,
// each line prefixed with its source. Ctrl+C stops both.
import { spawn } from "node:child_process";
import { mkdirSync } from "node:fs";
import { join } from "node:path";
import { apiProject, devConnectionString } from "./lib/dev-db.mjs";
import { repoRoot, runOrExit } from "./lib/proc.mjs";

const apiUrl = "http://127.0.0.1:8080";
// The development file store (TOOL-45 ignores `.data/`). The API refuses to start when the
// folder is missing (08-self-hosting.md HOST-65), and a clean clone has none, so create it here
// and hand the API its absolute path, which does not depend on the directory `dotnet watch`
// starts the API in.
const storagePath = join(repoRoot, ".data", "files");
mkdirSync(storagePath, { recursive: true });

await runOrExit("docker compose -f compose.dev.yaml up -d --wait");
await runOrExit("node scripts/db.mjs migrate", {
  env: { ConnectionStrings__Tenure: devConnectionString },
});

const children = [];
function start(name, command, env) {
  const child = spawn(command, { cwd: repoRoot, shell: true, env: { ...process.env, ...env } });
  const prefix = (stream, target) => {
    let rest = "";
    stream.on("data", (chunk) => {
      const parts = (rest + chunk).split(/\r?\n/);
      rest = parts.pop() ?? "";
      for (const line of parts) target.write(`[${name}] ${line}\n`);
    });
  };
  prefix(child.stdout, process.stdout);
  prefix(child.stderr, process.stderr);
  child.on("exit", (code) => {
    console.log(`[${name}] exited with code ${code}`);
    for (const other of children) other.kill();
    process.exit(code ?? 1);
  });
  children.push(child);
}

start("api", `dotnet watch --project ${apiProject} run --no-launch-profile`, {
  ConnectionStrings__Tenure: devConnectionString,
  ASPNETCORE_ENVIRONMENT: "Development",
  ASPNETCORE_URLS: apiUrl,
  Tenure__Storage__Path: storagePath,
  // Mail goes to the Mailpit container of compose.dev.yaml, read at http://localhost:8025.
  Tenure__Email__Host: "127.0.0.1",
  Tenure__Email__Port: "1025",
  Tenure__Email__Security: "None",
  Tenure__Email__From: "Tenure <tenure@example.com>",
  DOTNET_WATCH_RESTART_ON_RUDE_EDIT: "true",
});
start("web", "pnpm --filter web dev", { API_INTERNAL_URL: apiUrl });

process.on("SIGINT", () => {
  for (const child of children) child.kill();
  process.exit(0);
});
