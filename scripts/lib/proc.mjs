// Small process helpers shared by the root scripts. Commands are passed as one string and run
// through the shell, so `pnpm` and `dotnet` resolve the same way on Windows, macOS and Linux.
import { execSync, spawn } from "node:child_process";
import { fileURLToPath } from "node:url";

export const repoRoot = fileURLToPath(new URL("../..", import.meta.url));

/** Runs a command with inherited output and resolves with its exit code. */
export function run(command, options = {}) {
  return new Promise((resolve) => {
    const child = spawn(command, {
      cwd: options.cwd ?? repoRoot,
      env: { ...process.env, ...options.env },
      shell: true,
      stdio: options.stdio ?? "inherit",
    });
    child.on("exit", (code) => resolve(code ?? 1));
  });
}

/** Runs a command and returns its standard output, or throws when it fails. */
export function capture(command, options = {}) {
  return execSync(command, {
    cwd: options.cwd ?? repoRoot,
    encoding: "utf8",
    input: options.input,
    maxBuffer: 256 * 1024 * 1024,
    stdio: [
      options.input === undefined ? "ignore" : "pipe",
      "pipe",
      options.quiet ? "ignore" : "inherit",
    ],
  });
}

/** Runs a command and exits the current process when it fails. */
export async function runOrExit(command, options = {}) {
  const code = await run(command, options);
  if (code !== 0) process.exit(code);
}

/** Drops a leading `--` that pnpm passes through from `pnpm <script> -- <args>`. */
export function passedArguments() {
  const args = process.argv.slice(2);
  return args[0] === "--" ? args.slice(1) : args;
}

/** Quotes an argument for the shell when it holds anything but safe characters. */
export function quote(argument) {
  return /^[\w@%+=:,./*-]+$/.test(argument) ? argument : `"${argument.replaceAll('"', '\\"')}"`;
}

export const seconds = (start) => ((performance.now() - start) / 1000).toFixed(1);
