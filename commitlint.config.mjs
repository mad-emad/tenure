// Commit message rules (06-tooling.md TOOL-38, TOOL-39). Module scopes are read from the API's
// feature folders at run time, so a module and its scope cannot drift apart.
import { existsSync, readdirSync } from "node:fs";

const featuresFolder = new URL("./apps/api/src/Tenure.Api/Features/", import.meta.url);

const kebab = (name) => name.replace(/([a-z0-9])([A-Z])/g, "$1-$2").toLowerCase();

const moduleScopes = existsSync(featuresFolder)
  ? readdirSync(featuresFolder, { withFileTypes: true })
      .filter((entry) => entry.isDirectory())
      .map((entry) => kebab(entry.name))
  : [];

const fixedScopes = [
  "api",
  "web",
  "ui",
  "contract",
  "db",
  "demo",
  "deploy",
  "deps",
  "tooling",
  "docs",
  "spec",
  "repo",
];

export default {
  extends: ["@commitlint/config-conventional"],
  rules: {
    "type-enum": [
      2,
      "always",
      ["feat", "fix", "refactor", "perf", "test", "docs", "build", "chore", "revert"],
    ],
    "scope-empty": [2, "never"],
    "scope-enum": [2, "always", [...new Set([...moduleScopes, ...fixedScopes])]],
    "header-max-length": [2, "always", 72],
    "subject-case": [2, "always", "lower-case"],
    "subject-full-stop": [2, "never", "."],
    "body-leading-blank": [2, "always"],
    "body-max-line-length": [2, "always", 100],
    "footer-max-line-length": [2, "always", 100],
  },
};
