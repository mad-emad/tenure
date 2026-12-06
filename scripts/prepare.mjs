// Runs after `pnpm install`: installs the Git hooks (06-tooling.md TOOL-34) and the local .NET
// tools (TOOL-42).
//
// Lefthook refuses to install while any `core.hooksPath` is set, and with `--force` it would
// write into that path, which may be a folder shared by every repository on the machine. So
// when a hooks path is set, lefthook is pointed at this repository's own hooks folder for this
// one call, through Git's per-process configuration variables; no Git configuration is changed.
// The folder is taken from the common Git directory, because in a worktree `.git` is a file.
import { execFileSync, execSync } from "node:child_process";

function git(args) {
  try {
    return execFileSync("git", args, { encoding: "utf8" }).trim();
  } catch {
    return "";
  }
}

if (git(["rev-parse", "--is-inside-work-tree"]) !== "true") {
  console.log("prepare: not a Git work tree, hooks not installed");
} else {
  const hooksPath = git(["config", "--get", "core.hooksPath"]);
  const ownHooks = `${git(["rev-parse", "--path-format=absolute", "--git-common-dir"])}/hooks`;
  const env = hooksPath
    ? {
        ...process.env,
        GIT_CONFIG_COUNT: "1",
        GIT_CONFIG_KEY_0: "core.hooksPath",
        GIT_CONFIG_VALUE_0: ownHooks,
      }
    : process.env;
  const command = hooksPath ? "pnpm exec lefthook install --force" : "pnpm exec lefthook install";
  if (hooksPath) {
    console.log(
      `prepare: core.hooksPath is set (${hooksPath}); installing the hooks into ${ownHooks}`,
    );
  }
  execSync(command, { stdio: "inherit", env });
}

execFileSync("dotnet", ["tool", "restore"], { stdio: "inherit" });
