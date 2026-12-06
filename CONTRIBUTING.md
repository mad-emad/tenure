# Contributing to Tenure

Thank you for helping. Read [`AGENTS.md`](AGENTS.md) first: it holds the rules every change
follows, for people and agents alike. This file covers only how to set up, which commands to
run, how to write a commit, and how the hooks work.

## Prerequisites

Exact versions live in the manifests (`global.json`, `.node-version`, `package.json`); install
what they name.

- **Node.js** — <https://nodejs.org> or a version manager such as fnm (`fnm use` reads
  `.node-version`).
- **pnpm** — `corepack enable`, or <https://pnpm.io/installation>. pnpm switches to the version
  in `package.json` (`packageManager`) by itself.
- **.NET SDK** — <https://dotnet.microsoft.com/download>; `global.json` pins it.
- **A container engine** (Docker Desktop, Docker Engine or Podman) for `compose.dev.yaml`, **or**
  a PostgreSQL 18 server of your own for the tests (see "The test database").
- **gitleaks** 8 — <https://github.com/gitleaks/gitleaks#installing>. The pre-commit hook fails
  without it on purpose: a secret scanner that does not run looks exactly like one that found
  nothing.

Then, from the repository root:

```sh
pnpm install   # also installs the Git hooks and restores the .NET tools
pnpm dev       # PostgreSQL, the test database and Mailpit, then the API and the web app
```

The web app is at <http://localhost:3000>, the API at <http://localhost:8080> and the caught
emails at <http://localhost:8025>.

## Commands

Run every command from the repository root.

| Command                   | Does                                                                                                                                                    |
| ------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `pnpm install`            | installs JavaScript dependencies; `prepare` then installs the Git hooks and runs `dotnet tool restore`                                                  |
| `pnpm dev`                | starts `compose.dev.yaml`, applies migrations to the development database, then runs the API (`dotnet watch`) and the web app (`next dev`) side by side |
| `pnpm build`              | builds the .NET solution and the web app                                                                                                                |
| `pnpm format`             | Oxfmt and CSharpier over the whole repository, writing changes                                                                                          |
| `pnpm lint`               | Oxlint over the web app with type-aware rules (.NET analyzers run in every build)                                                                       |
| `pnpm lint:fix`           | the same, fixing what can fix itself                                                                                                                    |
| `pnpm typecheck`          | `next typegen`, then `tsc --noEmit` in `apps/web`                                                                                                       |
| `pnpm test`               | all API tests and all web tests; no end-to-end                                                                                                          |
| `pnpm test:api -- <args>` | the API tests, with test-platform arguments passed through, for example `--filter-namespace "*Features.Leave*"`                                         |
| `pnpm test:web -- <args>` | Vitest, with arguments passed through, for example `related --run <files>`                                                                              |
| `pnpm e2e`                | Playwright end-to-end tests against the Compose stack                                                                                                   |
| `pnpm check`              | the fast loop: checks only what your changed files can break                                                                                            |
| `pnpm gen:api`            | builds the API (writing `contracts/openapi.json`), regenerates the web client and the permission golden file                                            |
| `pnpm db:migrate`         | applies migrations to the development database                                                                                                          |
| `pnpm db:reset`           | drops, recreates and migrates the development database (refuses any other database)                                                                     |
| `pnpm db:seed`            | provisions a demo organization in the development database                                                                                              |
| `pnpm test:db:prune`      | drops old `tenure_test_*` databases from the test server                                                                                                |
| `pnpm verify`             | the full gate; it must pass before any change is merged                                                                                                 |
| `pnpm knip`               | the unused-code check alone                                                                                                                             |
| `pnpm deny-list:history`  | the private-name and secret scans over the whole history, before a release                                                                              |

## The test database

API tests run against a real PostgreSQL 18 server, chosen in this order:

1. If the environment variable `TENURE_TEST_DB` holds a connection string (to a role that may
   create databases), the tests use that server. This works without any container engine.
2. Otherwise they use the `test-db` service of `compose.dev.yaml` on `127.0.0.1:5433`, which
   `pnpm dev` starts. It keeps its data in memory and trades durability for speed, so it only
   ever holds throwaway test data.
3. If neither answers, the tests start the same image themselves through Testcontainers.

The tests create one database per schema version (`tenure_test_<hash>`); `pnpm test:db:prune`
removes the ones you no longer need.

## Commits

Commit messages follow [Conventional Commits](https://www.conventionalcommits.org), checked by
commitlint:

- `type(scope): subject`, at most 72 characters, subject in the imperative and lower case, no
  trailing period; `!` after the scope marks a breaking change.
- Types: `feat`, `fix`, `refactor`, `perf`, `test`, `docs`, `build`, `chore`, `revert`.
- A scope is required: an API module folder name in kebab case (for example `leave`), or one of
  `api`, `web`, `ui`, `contract`, `db`, `demo`, `deploy`, `deps`, `tooling`, `docs`, `spec`,
  `repo`.
- A body, when present, explains why; lines of at most 100 characters.

## Hooks

`pnpm install` installs the Git hooks (Lefthook):

- **pre-commit**: the secret scan (gitleaks), the private-name deny-list and a 1 MB limit per
  file, Oxfmt and Oxlint on staged web files, CSharpier on staged C# files. The formatters fix
  and re-stage files instead of failing.
- **commit-msg**: commitlint and the deny-list.
- **pre-push**: `pnpm verify`.

Never bypass a hook (`--no-verify`, `LEFTHOOK=0`) and never delete one. If a hook is too slow,
make it faster; if it fails for a reason outside your change (for example gitleaks missing), fix
the environment.

## Changing the specification

The specification in `docs/spec/` is the source of every rule. If two chapters disagree, or a
decision is missing, do not pick silently: open an issue (or note it in your work package's
handover) naming the requirement ids involved. The owner settles it and amends the
specification in a commit with the `spec` scope.
