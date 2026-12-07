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

// Windows' shell refuses a command line over 8,191 characters, which a package-sized branch
// exceeds, so a step that takes file names runs once per chunk of them.
const maxListLength = 6000;
const chunks = (files) => {
  const result = [[]];
  let length = 0;
  for (const file of files) {
    const size = quote(file).length + 1;
    if (length + size > maxListLength && result.at(-1).length > 0) {
      result.push([]);
      length = 0;
    }
    result.at(-1).push(file);
    length += size;
  }
  return result;
};
const stepPerChunk = async (name, files, command, options) => {
  const parts = chunks(files);
  for (const [index, part] of parts.entries()) {
    const label = parts.length > 1 ? `${name} (${index + 1}/${parts.length})` : name;
    await step(label, command(list(part)), options);
  }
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
  await stepPerChunk(
    "format",
    formattable,
    (files) => `pnpm exec oxfmt --no-error-on-unmatched-pattern ${files}`,
  );
}

let typechecked = false;
if (csharp.length > 0) {
  await stepPerChunk("csharpier", csharp, (files) => `dotnet csharpier format ${files}`);
  const before = contractHash();
  await step("api build", `dotnet build ${testProject} --no-restore --nologo -v q`);

  // Common code, Program.cs and the shared test support are under every test, so a change to
  // any of them runs the whole suite.
  const touchesCommon =
    apiSource.some((file) => file.includes("/Common/") || file.endsWith("/Program.cs")) ||
    apiTests.some((file) => file.startsWith("apps/api/tests/Tenure.Api.Tests/Support/"));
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
      "api tests (all: shared code changed)",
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
    await stepPerChunk(
      "lint",
      relative(webLintable),
      (files) => `pnpm exec oxlint --deny-warnings --no-error-on-unmatched-pattern ${files}`,
      { cwd: join(repoRoot, "apps", "web") },
    );
  }
  if (!typechecked) await step("typecheck", "pnpm typecheck");
  await stepPerChunk(
    "web tests (related)",
    relative(webSource),
    (files) => `pnpm test:web -- related --run ${files}`,
  );
}

console.log(`check: done in ${seconds(start)} s (${changed.length} changed files).`);
