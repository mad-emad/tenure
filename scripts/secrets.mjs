// Secret scan (06-tooling.md TOOL-36, 04-security.md SEC-77). Fails with an install hint when
// gitleaks is missing or is not version 8, because a scanner that does not run looks exactly
// like one that found nothing.
//   node scripts/secrets.mjs            staged changes (the pre-commit hook)
//   node scripts/secrets.mjs --history  the whole history (before the repository goes public)
import { capture, run } from "./lib/proc.mjs";

const hint = "Install gitleaks 8 (https://github.com/gitleaks/gitleaks#installing) and retry.";

let version;
try {
  version = capture("gitleaks version", { quiet: true }).trim();
} catch {
  console.error(`secrets: gitleaks is not installed. ${hint}`);
  process.exit(1);
}
if (!/^v?8\./.test(version)) {
  console.error(`secrets: gitleaks ${version} found, version 8 is required. ${hint}`);
  process.exit(1);
}

const scope = process.argv.includes("--history") ? "" : " --staged";
process.exit(await run(`gitleaks git${scope} --redact --no-banner --config .gitleaks.toml`));
