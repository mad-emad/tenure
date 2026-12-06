// The lint self-test (06-tooling.md TOOL-41): Oxlint runs once with the real configuration over
// the fixtures, and each fixture must report exactly the rule ids its first line expects. This is
// what turns "a JavaScript plugin silently stopped loading" into a failing test.
import { execFileSync } from "node:child_process";
import { readdirSync, readFileSync } from "node:fs";
import { join, relative } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";
import { z } from "zod";

const webRoot = fileURLToPath(new URL("../..", import.meta.url));
const fixturesRoot = join(webRoot, "tools", "lint", "fixtures");
const oxlintBin = join(webRoot, "node_modules", "oxlint", "bin", "oxlint");

const reportSchema = z.object({
  diagnostics: z.array(z.object({ code: z.string(), filename: z.string() })),
});

function listFiles(folder: string): string[] {
  return readdirSync(folder, { withFileTypes: true }).flatMap((entry) => {
    const path = join(folder, entry.name);
    if (entry.isDirectory()) return listFiles(path);
    return /\.tsx?$/.test(entry.name) ? [path] : [];
  });
}

// `// expect: tenure(logical-classes) x26`, `// expect: none`, or no line (a helper file).
function expectedCodes(path: string): string[] {
  const match = /^\/\/ expect: (\S+)(?: x(\d+))?/.exec(readFileSync(path, "utf8"));
  if (match?.[1] === undefined || match[1] === "none") return [];
  return Array.from({ length: Number(match[2] ?? "1") }, () => match[1] ?? "");
}

function lintFixtures(): Map<string, string[]> {
  let output: string;
  try {
    output = execFileSync(
      process.execPath,
      [oxlintBin, "--no-ignore", "--format", "json", "tools/lint/fixtures"],
      { cwd: webRoot, encoding: "utf8", maxBuffer: 16 * 1024 * 1024 },
    );
  } catch (error) {
    // Oxlint exits 1 when it reports errors, which every fixture except the clean one does.
    output = z.object({ stdout: z.string() }).parse(error).stdout;
  }
  const report = reportSchema.parse(JSON.parse(output.slice(output.indexOf("{"))));
  const byFile = new Map<string, string[]>();
  for (const { filename, code } of report.diagnostics) {
    const key = filename.replaceAll("\\", "/");
    byFile.set(key, [...(byFile.get(key) ?? []), code]);
  }
  return byFile;
}

describe("lint configuration", () => {
  const reports = lintFixtures();
  const fixtures = listFiles(fixturesRoot);

  it("finds the fixtures", () => {
    expect(fixtures.length).toBeGreaterThan(20);
  });

  it.each(fixtures.map((path) => [relative(webRoot, path).replaceAll("\\", "/"), path]))(
    "%s reports exactly what it expects",
    (name, path) => {
      expect((reports.get(name) ?? []).toSorted()).toEqual(expectedCodes(path).toSorted());
    },
  );
});
