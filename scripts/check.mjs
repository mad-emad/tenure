// pnpm check: the fast inner loop for changed files only (07-testing.md TEST-42). Changed files
// are the union of uncommitted changes, untracked files and commits since the merge-base with
// main. Each step runs only when a changed file can break what it checks.
import { createHash } from "node:crypto";
import { existsSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { testProject } from "./lib/dev-db.mjs";
import { capture, quote, repoRoot, runOrExit, seconds } from "./lib/proc.mjs";

const lines = (text) =>
  text
    .split("\n")
    .map((line) => line.trim())
    .filter(Boolean);
const gitFiles = (command) => {
  try {
    return lines(capture(command, { quiet: true }));
  } catch {
    return [];
  }
};

const base = gitFiles("git merge-base main HEAD")[0];
const changed = [
  ...new Set([
    ...gitFiles("git diff --name-only HEAD"),
    ...gitFiles("git ls-files --others --exclude-standard"),
    ...(base ? gitFiles(`git diff --name-only ${base} HEAD`) : []),
  ]),
].filter((file) => existsSync(join(repoRoot, file)));

const start = performance.now();
const list = (files) => files.map(quote).join(" ");
const step = async (name, command, options) => {
  console.log(`▶ ${name}`);
  await runOrExit(command, options);
};
const contractHash = () => {
  const path = join(repoRoot, "contracts", "openapi.json");
  return existsSync(path) ? createHash("sha256").update(readFileSync(path)).digest("hex") : "";
};

const formattable = changed.filter((file) => /\.(?:ts|tsx|css|json|md)$/.test(file));
const webSource = changed.filter((file) => file.startsWith("apps/web/src/"));
const webLintable = webSource.filter((file) => /\.tsx?$/.test(file));
const csharp = changed.filter((file) => file.endsWith(".cs"));
const apiSource = csharp.filter((file) => file.startsWith("apps/api/src/"));
const apiTests = csharp.filter((file) => file.startsWith("apps/api/tests/"));

if (changed.length === 0) {
  console.log("check: no changed files.");
  process.exit(0);
}

if (formattable.length > 0) {
  await step("format", `pnpm exec oxfmt --no-error-on-unmatched-pattern ${list(formattable)}`);
}

let typechecked = false;
if (csharp.length > 0) {
  await step("csharpier", `dotnet csharpier format ${list(csharp)}`);
  const before = contractHash();
  await step("api build", `dotnet build ${testProject} --no-restore --nologo -v q`);

  const touchesCommon = apiSource.some((file) => file.includes("/Common/"));
  const modules = [
    ...new Set(
      apiSource
        .map((file) => /\/Features\/([^/]+)\//.exec(file)?.[1])
        .filter((name) => name !== undefined),
    ),
  ];
  const testNamespaces = [
    ...new Set(
      apiTests.map((file) =>
        file
          .replace(/^apps\/api\/tests\//, "")
          .replace(/\/[^/]+\.cs$/, "")
          .replaceAll("/", "."),
      ),
    ),
  ];
  if (touchesCommon) {
    await step(
      "api tests (all: Common changed)",
      `dotnet test --project ${testProject} --no-build`,
    );
  } else if (modules.length > 0 || testNamespaces.length > 0) {
    const filters = [
      ...modules.map((name) => `--filter-namespace "*Features.${name}*"`),
      ...(modules.length > 0 ? ['--filter-namespace "*Architecture*"'] : []),
      ...testNamespaces.map((namespace) => `--filter-namespace "${namespace}"`),
    ];
    await step(
      "api tests (changed modules)",
      `dotnet test --project ${testProject} --no-build ${filters.join(" ")}`,
    );
  }

  if (contractHash() !== before) {
    await step("gen:api (contract changed)", "pnpm gen:api");
    await step("typecheck", "pnpm typecheck");
    typechecked = true;
  }
}

if (webSource.length > 0) {
  const relative = (files) => files.map((file) => file.replace(/^apps\/web\//, ""));
  if (webLintable.length > 0) {
    await step(
      "lint",
      `pnpm exec oxlint --deny-warnings --no-error-on-unmatched-pattern ${list(relative(webLintable))}`,
      {
        cwd: join(repoRoot, "apps", "web"),
      },
    );
  }
  if (!typechecked) await step("typecheck", "pnpm typecheck");
  await step("web tests (related)", `pnpm test:web -- related --run ${list(relative(webSource))}`);
}

console.log(`check: done in ${seconds(start)} s (${changed.length} changed files).`);
