// pnpm test:db:prune (07-testing.md TEST-12): drop every tenure_test_* database on the test server
// except the one for the current schema. The schema hash is the first 12 hex characters of the
// SHA-256 of the migration files (path and content, sorted by path), which the test fixture of
// TEST-11 must compute the same way. TENURE_TEST_DB, when set, names the server (it needs `psql`);
// otherwise the `test-db` service of compose.dev.yaml is used through `docker compose exec`.
import { createHash } from "node:crypto";
import { existsSync, readdirSync, readFileSync } from "node:fs";
import { join, relative } from "node:path";
import { apiProject, parseConnectionString } from "./lib/dev-db.mjs";
import { capture, repoRoot } from "./lib/proc.mjs";

const migrations = join(repoRoot, apiProject, "Common", "Persistence", "Migrations");

function listFiles(folder) {
  if (!existsSync(folder)) return [];
  return readdirSync(folder, { withFileTypes: true }).flatMap((entry) =>
    entry.isDirectory() ? listFiles(join(folder, entry.name)) : [join(folder, entry.name)],
  );
}

const hash = createHash("sha256");
for (const file of listFiles(migrations).toSorted()) {
  hash.update(relative(migrations, file).replaceAll("\\", "/"));
  hash.update(readFileSync(file));
}
const current = `tenure_test_${hash.digest("hex").slice(0, 12)}`;

function psql(sql) {
  const server = process.env.TENURE_TEST_DB;
  if (!server) {
    return capture(
      `docker compose -f compose.dev.yaml exec -T test-db psql -U postgres -At -c "${sql}"`,
    );
  }
  const { host, port, username, password } = parseConnectionString(server);
  process.env.PGHOST = host ?? "127.0.0.1";
  process.env.PGPORT = port ?? "5432";
  process.env.PGUSER = username ?? "postgres";
  if (password) process.env.PGPASSWORD = password;
  return capture(`psql -d postgres -At -c "${sql}"`);
}

const databases = psql("SELECT datname FROM pg_database WHERE datname LIKE 'tenure\\_test\\_%'")
  .split("\n")
  .map((name) => name.trim())
  .filter((name) => /^tenure_test_[0-9a-z_]+$/.test(name));
const stale = databases.filter((name) => name !== current && !name.startsWith(`${current}_`));
for (const name of stale) {
  psql(`DROP DATABASE \\"${name}\\" WITH (FORCE)`);
  console.log(`dropped ${name}`);
}
console.log(`test-db-prune: kept ${current}; dropped ${stale.length} of ${databases.length}.`);
