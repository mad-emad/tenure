// pnpm dev (06-tooling.md TOOL-42): start compose.dev.yaml, apply migrations to the development
// database, then run the API with `dotnet watch` and the web app with `next dev` side by side,
// each line prefixed with its source. Ctrl+C stops both.
import { spawn } from "node:child_process";
import { apiProject, devConnectionString } from "./lib/dev-db.mjs";
import { repoRoot, runOrExit } from "./lib/proc.mjs";

const apiUrl = "http://127.0.0.1:8080";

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
  DOTNET_WATCH_RESTART_ON_RUDE_EDIT: "true",
});
start("web", "pnpm --filter web dev", { API_INTERNAL_URL: apiUrl });

process.on("SIGINT", () => {
  for (const child of children) child.kill();
  process.exit(0);
});
