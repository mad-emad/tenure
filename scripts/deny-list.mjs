// Brand deny-list (06-tooling.md TOOL-37, 04-security.md SEC-78). The list lives outside the
// repository: `.denylist.local` at the root, or the file named by TENURE_DENYLIST_FILE. One
// case-insensitive literal per line; `#` starts a comment. A hit is reported by file and list line,
// never by the name itself, so the output does not publish what the list protects.
//   --staged          added lines of the staged diff; also rejects any staged file over 1 MB
//   --message <file>  a commit message
//   --tree            the working tree, through git grep (pnpm verify)
//   --history         every commit of every branch (before the repository goes public)
import { execFileSync } from "node:child_process";
import { existsSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { capture, repoRoot } from "./lib/proc.mjs";

const maxStagedBytes = 1024 * 1024;
const [mode, argument] = process.argv.slice(2);

function loadTerms() {
  const path = process.env.TENURE_DENYLIST_FILE || join(repoRoot, ".denylist.local");
  if (!existsSync(path)) return undefined;
  return readFileSync(path, "utf8")
    .split(/\r?\n/)
    .map((line, index) => ({ term: line.replace(/#.*/, "").trim().toLowerCase(), line: index + 1 }))
    .filter(({ term }) => term !== "");
}

function hitsIn(text, terms) {
  const lower = text.toLowerCase();
  return terms.filter(({ term }) => lower.includes(term));
}

function fail(lines, hint = "remove the private name before committing (06-tooling.md TOOL-37).") {
  for (const line of lines) console.error(`deny-list: ${line}`);
  console.error(`deny-list: ${hint}`);
  process.exit(1);
}

// One `git diff --raw` and one `git cat-file --batch-check` for all staged files, because a
// process per file costs a tenth of a second each on Windows.
function checkStagedSizes() {
  // Without rename detection every record holds one path, so the fields pair up two by two.
  const fields = capture(
    "git diff --cached --raw -z --no-abbrev --no-renames --diff-filter=ACM",
  ).split("\0");
  const staged = [];
  for (let index = 0; index + 1 < fields.length; index += 2) {
    staged.push({ blob: fields[index].split(" ")[3], file: fields[index + 1] });
  }
  if (staged.length === 0) return;
  const sizes = capture('git cat-file "--batch-check=%(objectsize)"', {
    input: `${staged.map(({ blob }) => blob).join("\n")}\n`,
  }).split("\n");
  const large = staged
    .map(({ file }, index) => ({ file, size: Number(sizes[index]) }))
    .filter(({ size }) => size > maxStagedBytes);
  if (large.length > 0) {
    fail(
      large.map(({ file, size }) => `${file} is ${size} bytes; the limit is 1 MB (1048576 bytes)`),
      "keep large files out of the repository (06-tooling.md 4.2).",
    );
  }
}

function checkStagedLines(terms) {
  const problems = [];
  let file = "";
  for (const line of capture("git diff --cached -U0 --no-color --no-ext-diff").split("\n")) {
    if (line.startsWith("+++ ")) file = line.slice(6);
    else if (line.startsWith("+")) {
      for (const hit of hitsIn(line, terms))
        problems.push(`${file} adds a name on list line ${hit.line}`);
    }
  }
  if (problems.length > 0) fail([...new Set(problems)]);
}

function checkMessage(terms) {
  const message = readFileSync(argument, "utf8")
    .split(/\r?\n/)
    .filter((line) => !line.startsWith("#"))
    .join("\n");
  const hits = hitsIn(message, terms);
  if (hits.length > 0)
    fail(hits.map((hit) => `the commit message holds a name on list line ${hit.line}`));
}

function checkTree(terms) {
  const problems = [];
  for (const { term, line } of terms) {
    let files = "";
    try {
      // No shell: the term goes to git as one argument, whatever characters it holds.
      files = execFileSync("git", ["grep", "--untracked", "-I", "-i", "-F", "-l", "-e", term], {
        cwd: repoRoot,
        encoding: "utf8",
        maxBuffer: 256 * 1024 * 1024,
        stdio: ["ignore", "pipe", "ignore"],
      });
    } catch {
      continue; // git grep exits 1 when nothing matches
    }
    for (const file of files.split("\n").filter(Boolean))
      problems.push(`${file} holds a name on list line ${line}`);
  }
  if (problems.length > 0) fail(problems);
}

function checkHistory(terms) {
  const problems = new Set();
  let commit = "";
  const log = capture("git log --all -p --no-color --no-ext-diff --format=commit:%H%n%B");
  for (const line of log.split("\n")) {
    if (line.startsWith("commit:")) commit = line.slice(7, 19);
    for (const hit of hitsIn(line, terms))
      problems.add(`commit ${commit} holds a name on list line ${hit.line}`);
  }
  if (problems.size > 0) fail([...problems]);
}

if (!["--staged", "--message", "--tree", "--history"].includes(mode)) {
  console.error(
    "usage: node scripts/deny-list.mjs --staged | --message <file> | --tree | --history",
  );
  process.exit(2);
}
if (mode === "--staged") checkStagedSizes();
const terms = loadTerms();
if (terms === undefined) {
  console.log("deny-list: no .denylist.local or TENURE_DENYLIST_FILE; name check skipped.");
  process.exit(0);
}
if (mode === "--staged") checkStagedLines(terms);
if (mode === "--message") checkMessage(terms);
if (mode === "--tree") checkTree(terms);
if (mode === "--history") checkHistory(terms);
