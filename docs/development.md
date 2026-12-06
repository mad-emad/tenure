# Development notes

Measured facts about the local toolchain that the specification asks the foundation package to
confirm (`07-testing.md` TEST-45, `06-tooling.md` TOOL-40, `05-architecture.md` WEB-15, §5.6).
Set-up and commands are in [`CONTRIBUTING.md`](../CONTRIBUTING.md); rules are in
[`AGENTS.md`](../AGENTS.md).

All times were measured on 2026-12-06 on the owner's Windows 11 machine (Git Bash, Docker
Desktop, the test database of `compose.dev.yaml` running) with the near-empty tree of WP-00.
"Warm" means a repeated run with build outputs and caches in place.

## Hook times

| Hook                                 | What ran                                       | Measured                                                                                                      | Budget (TOOL-35)        |
| ------------------------------------ | ---------------------------------------------- | ------------------------------------------------------------------------------------------------------------- | ----------------------- |
| pre-commit, no web or C# file staged | gitleaks, deny-list, Oxfmt                     | 1.8 to 2.6 s (gitleaks is the longest job, 1.8 to 2.6 s)                                                      | target 2 s, ceiling 5 s |
| pre-commit, web TypeScript staged    | the above plus Oxlint (type-aware) after Oxfmt | 3.5 to 4.2 s (Oxfmt 0.8 to 1.0 s, then Oxlint 2.5 to 2.9 s); one run at 5.1 s while other builds were running | target 2 s, ceiling 5 s |
| pre-commit, C# staged                | the above plus CSharpier, in parallel          | CSharpier 1.0 to 1.9 s; total unchanged                                                                       | target 2 s, ceiling 5 s |
| commit-msg                           | commitlint, then the deny-list                 | 2.0 to 4.1 s (commitlint alone, started with `node`, takes 1.9 s; the deny-list 0.2 s)                        | under 1 s               |
| pre-push                             | `pnpm verify`                                  | 24 to 40 s (see below)                                                                                        | the `verify` budget     |

The pre-commit hook stays under its ceiling but above its target when TypeScript is staged,
because type-aware Oxlint needs about 2.5 s to load the project. The commit-msg hook is over its
target: commitlint itself needs about 1.9 s to load its configuration on this machine.

## `pnpm verify`

| Step                     | Warm (fresh clone, second run) | Cold (fresh clone, first run after `pnpm install`) |
| ------------------------ | ------------------------------ | -------------------------------------------------- |
| 1 Lockfiles              | 1.7 s                          | 1.8 s                                              |
| 2 Format                 | 3.0 s                          | 3.0 s                                              |
| 3 Deny-list              | 0.1 s                          | 0.2 s                                              |
| 4 API build              | 3.3 s                          | 4.8 s                                              |
| 5a API tests             | 4.0 s                          | 5.0 s                                              |
| 5b Pending model changes | 5.2 s                          | 4.4 s                                              |
| 6a Client and drift      | 9.8 s                          | 10.4 s                                             |
| 6b Type-check            | 4.6 s                          | 6.6 s                                              |
| 6c Lint                  | 5.0 s                          | 6.9 s                                              |
| 6d Web tests             | 7.9 s                          | 9.4 s                                              |
| 6e Dead code             | 7.2 s                          | 8.9 s                                              |
| **Total**                | **25.9 s**                     | **29.6 s**                                         |

Other runs in the working copy took 24.4 s to 39.7 s. The budget is a target of 90 s and a
ceiling of 180 s. Steps 6b to 6e run in parallel, so each of them is slower than when it runs
alone.

## Other commands

| Command                                                                                                                | Warm         | Cold   |
| ---------------------------------------------------------------------------------------------------------------------- | ------------ | ------ |
| `pnpm install --frozen-lockfile` on a fresh clone                                                                      |              | 46.7 s |
| one module's filtered API tests (`pnpm test:api -- --filter-namespace "*Features.Leave*"`, incremental build included) | 5.6 to 7.2 s |        |
| the same through `dotnet test --no-build`                                                                              | 3.8 to 4.9 s |        |
| the full API suite (`pnpm test:api`)                                                                                   | 5.3 to 6.2 s |        |
| `pnpm typecheck`                                                                                                       | 2.5 to 3.2 s |        |
| the Vitest suite (`pnpm test:web`; Vitest reports 2.4 s)                                                               | 4.8 to 6.3 s |        |
| `pnpm lint`                                                                                                            | 3.2 to 3.5 s |        |
| `pnpm knip`                                                                                                            | 4.6 to 5.2 s |        |
| `pnpm gen:api`                                                                                                         | 8.5 s        |        |
| `pnpm check`, no change                                                                                                | 1.1 s        |        |
| `pnpm check`, one web file changed                                                                                     | 9.1 s        |        |
| `pnpm check`, one API file under `Features/Setup/` changed                                                             | 9.4 s        |        |
| `pnpm --filter web build`                                                                                              |              | 14.1 s |

The API test project holds no tests yet. The API test times above were taken with three
throwaway tests (not committed) so that a filter had something to select. They measure what
the runner itself costs. They cannot yet say anything about the database fixture, which WP-01
builds. The following TEST-45 items need that fixture and are left to WP-01: the time to create a
minimal test organization (TEST-14); that container reuse works and that `TENURE_TEST_DB`
works without a container engine (TEST-10); and that two worktrees on different schema versions
share one test server (TEST-11). `pnpm e2e` has no journeys yet (WP-22), so it has no time.

## Microsoft Testing Platform filters

Confirmed on the pinned SDK with xUnit v3 (TEST-08, TEST-43). The commands of TEST-43 work as
written:

```text
pnpm test:api -- --filter-namespace "*Features.Leave*"                            # one module
pnpm test:api -- --filter-namespace "*Features.Leave*" --filter-trait "Kind=Unit"  # one module, unit only
pnpm test:api -- --filter-trait "Kind=Integration"                                 # every integration test
dotnet test --project apps/api/tests/Tenure.Api.Tests --no-build --filter-namespace "*Features.Leave*" --filter-namespace "*Architecture*"
```

- `--filter-namespace` takes a wildcard pattern (`*Features.Leave*`) or an exact namespace
  (`Tenure.Api.Tests.Features.Leave`).
- Several `--filter-namespace` options select the union; `--filter-namespace` together with
  `--filter-trait` selects the intersection.
- A run that selects no test passes: the test project adds `--ignore-exit-code 8` (zero tests)
  to `TestingPlatformCommandLineArguments`. `pnpm gen:api` relies on this until the permission
  golden-file test exists.
- `xunit.v3` adds no global `using Xunit;`, so each test file imports it.

## The forwarding route handler (WEB-15)

`scripts/proxy-proof.mjs` puts a small echo server in place of the API on port 18080. It starts
the standalone build (`apps/web/.next/standalone/apps/web/server.js`) on port 13000, with
`API_INTERNAL_URL` pointing at the echo server, and sends the three requests through
`/api/v1/*`:

```sh
pnpm --filter web build
node scripts/proxy-proof.mjs
```

Result:

```text
✔ cookies: Cookie seen by the API "tenure_session=abc123; tenure_hint=1"; Set-Cookie returned ["tenure_session=abc123; Path=/; HttpOnly; Secure; SameSite=Lax","tenure_hint=1; Path=/; Max-Age=3600; SameSite=Strict"]
✔ upload: 5243169 bytes sent (file 5242880), 5243169 received, SHA-256 equal, boundary kept, 120 ms
✔ problem details: status 422, application/problem+json, body identical (342 bytes)
```

- **Cookies.** The `Cookie` header reaches the API unchanged. Both `Set-Cookie` headers come
  back unchanged and separate, with every attribute kept.
- **Upload.** A multipart body holds a 5 MB file, the largest allowed upload (`04-security.md`
  SEC-44). It arrives byte for byte, with the same `Content-Type` and boundary.
- **ProblemDetails.** A `422 application/problem+json` body arrives with the same status, the
  same content type and identical bytes. The request also carries a query string.

The proof runs the standalone server output with Node.js. The Dockerfile that wraps it in an
image is WP-19's.

## Orval (§5.6, TOOL-19)

The confirmed `apps/web/orval.config.ts`, as committed:

```ts
import { defineConfig } from "orval";

// The typed client and TanStack Query options, generated from the committed contract
// (05-architecture.md §5.6, 06-tooling.md TOOL-19). Never edit the output.
export default defineConfig({
  tenure: {
    input: { target: "../../contracts/openapi.json" },
    output: {
      mode: "tags-split",
      target: "src/lib/api/generated",
      schemas: "src/lib/api/generated/model",
      client: "react-query",
      httpClient: "fetch",
      clean: true,
      override: {
        mutator: { path: "src/lib/api/fetcher.ts", name: "apiFetch" },
        fetch: { includeHttpResponseReturnType: false },
        // No `useQuery` or `useMutation` here: left unset, Orval makes a query hook of each GET
        // and a mutation hook of each other method (WEB-17). Setting `useQuery: true` would turn
        // POST, PUT and DELETE into queries as well.
        query: { signal: true },
        // The invitation preview is sent as POST but changes nothing (04-security.md SEC-87), so
        // it stays a query: the activate page reads it with one.
        operations: {
          PreviewInvitation: { query: { useQuery: true, useMutation: false } },
        },
      },
    },
  },
});
```

Option names confirmed against Orval 8.51.0 (`@orval/query`, `resolveQueryHookKinds`):

- `override.query.useQuery` and `override.query.useMutation` default by method: a GET gets a
  query hook (`useGetInstance`, `getGetInstanceQueryOptions`, `getGetInstanceQueryKey`) and every
  other method a mutation hook (`useSignIn`, `getSignInMutationOptions`). Setting
  `useQuery: true` globally applies it to every method, which is why POST operations once came
  out as queries. The config leaves both unset.
- `override.operations.<operationId>.query` overrides one operation. `PreviewInvitation` is a
  POST that changes nothing (SEC-87) and keeps a query hook with
  `{ useQuery: true, useMutation: false }`.
- A mutation hook takes `{ mutation: { onSuccess, … }, request }` and its variables are
  `{ data }` for a body, as in the Departments example of 05 §7.

It writes one folder per OpenAPI tag (`setup/setup.ts`), the schemas in `model/`, and two
barrel files (`index.ts`, `model/index.ts`). A sample of the output for `GET /api/v1/instance`
(`src/lib/api/generated/setup/setup.ts`, shortened):

```ts
import { apiFetch } from '../../fetcher';

export const getGetInstanceUrl = () => {
  return `/api/v1/instance`
}

export const getInstance = async ( options?: Parameters<typeof apiFetch>[1]): Promise<Response> => {
  return apiFetch<Response>(getGetInstanceUrl(),
  {
    ...options,
    method: 'GET'
  }
);}

export const getGetInstanceQueryKey = () => {
    return [
    `/api/v1/instance`
    ] as const;
    }

export const getGetInstanceQueryOptions = <TData = Awaited<ReturnType<typeof getInstance>>, TError = unknown>(...)
export function useGetInstance<TData = Awaited<ReturnType<typeof getInstance>>, TError = unknown>(...)
```

and `model/response.ts`:

```ts
export interface Response {
  setupRequired: boolean;
  demoEnabled: boolean;
  demoLifetimeHours: number;
}
```

The schema name `Response` comes from the record's own name. The schema names of
`05-architecture.md` API-66 are WP-01's work, and they also remove the clash with the global
`Response` type.

`pnpm gen:api` is idempotent. With `contracts/openapi.json` and the generated folder deleted, one
run writes them back byte for byte identical to the commit, and a second run changes nothing.
To make this hold, `scripts/gen-api.mjs` deletes the cache file of the OpenAPI build target
(`obj/Tenure.Api.OpenApiFiles.cache`) first. Without that, an up-to-date build does not write
the document again.

The drift check was proven on a throwaway branch. A field was added to the instance response
and committed without regenerating, and `pnpm verify` failed at step 6a, naming
`contracts/openapi.json` and `model/response.ts`. After `pnpm gen:api` and a commit of the two
files, `pnpm verify` passed.

## TypeScript

- `next typegen` exists in the pinned Next.js and writes the typed-route declarations that
  `tsc --noEmit` reads, so `pnpm typecheck` is `next typegen && tsc --noEmit` as specified.
- `next typegen` adds `"esModuleInterop": true` to `apps/web/tsconfig.json` once. The committed
  file already holds it, so later runs change nothing.
- TypeScript 7 no longer loads `@types/*` packages unless asked. The lint fixtures'
  `tsconfig.json` therefore names `"types": ["node"]`; the app gets the Node types through
  `next-env.d.ts`.

## Lint

- Every rule named in `apps/web/.oxlintrc.json` exists in the pinned Oxlint (checked against
  `oxlint --rules`).
- Oxlint provides 21 `nextjs/*` rules (TOOL-09: "21 of the 22") and 36 `jsx-a11y/*` rules, not 37
  as TOOL-09 says. All of them are on.
- The size rules of TOOL-10 all exist, so no source-test replacement (D71) is needed.
- `react/react-in-jsx-scope` (category `correctness` in this Oxlint) is off: the project uses
  the automatic JSX runtime (`"jsx": "react-jsx"`), where the rule is wrong.
- `import/no-unassigned-import` allows `**/*.css`, so the root layout can import
  `globals.css`.
- `tools/lint/*.mjs` (the local plugin) has the `no-unsafe-*` rules and `no-default-export`
  off: it is plain JavaScript, so every AST node is `any` to the type checker, and Oxlint loads
  plugins through their default export.
- The fixtures under `tools/lint/fixtures/` are excluded on the command line
  (`--ignore-pattern` in the `lint` script, `exclude` in the hook), not in `ignorePatterns`.
  The self-test runs Oxlint with `--no-ignore`, and `--no-ignore` does not lift
  `ignorePatterns`.
- The folder boundaries use the seven elements of TOOL-13. Two file-level rows of TOOL-12 are
  expressed with `fileInternalPath`: `ui` may import `lib` only at `utils.ts`, and `generated`
  only at `api/fetcher.ts`.
- The lint self-test, `tools/lint/lint-config.test.ts`, runs Oxlint once over the fixtures. It
  asserts the exact rule ids for each fixture; the first line of each fixture names them.

## Git hooks on a machine with a global `core.hooksPath`

Lefthook refuses to install while any `core.hooksPath` is set. With `--force` it writes into
whatever folder that setting names, which may be a folder shared by every repository on the
machine. `scripts/prepare.mjs` therefore runs `lefthook install --force` with Git's
per-process configuration (`GIT_CONFIG_COUNT`, `GIT_CONFIG_KEY_0=core.hooksPath`,
`GIT_CONFIG_VALUE_0=.git/hooks`). Lefthook then writes into this repository's `.git/hooks`, and
no Git configuration is changed.

On the owner's machine the global hooks folder holds a dispatcher. It scans the staged changes
with gitleaks, then runs the repository's own `.git/hooks/<name>`. A fresh clone therefore runs
Lefthook's hooks with no further step; this was checked on a clean clone, where commitlint
rejected a bad message. A working copy can instead set a repository-local
`core.hooksPath=.git/hooks`. The global dispatcher is then skipped, and Lefthook's own gitleaks
job does the scan.

Lefthook prints a "core.hooksPath is set" notice on every hook run on such a machine; it is
harmless.

## Development stack

- `pnpm dev` starts `compose.dev.yaml` and checks for migrations. Then it runs the API on
  `http://127.0.0.1:8080` (`dotnet watch`, `ASPNETCORE_ENVIRONMENT=Development`) and the web app
  on `http://localhost:3000`, with `API_INTERNAL_URL=http://127.0.0.1:8080`.
- Checked live:
  - `/health/live` answers 200.
  - `/health/ready` answers 200 with the database up and 503 with it stopped.
  - `/api/v1/instance` answers both directly and through the web app.
- The very first readiness probe after a cold start can report Unhealthy. Opening the first
  database connection took longer than the 2 s check timeout; every later probe took under
  0.2 s.
- EF Core 11 refuses `database update` while the project has no migration. Until WP-01 adds the
  first one, `pnpm db:migrate` prints "no migrations yet" and succeeds.
- `pnpm db:seed` exits with code 2 ("Unknown command 'seed'") until the `seed` command exists.
- Next.js 16.5 writes managed blocks into `apps/web/AGENTS.md` on every `next dev`.
  `next.config.ts` turns that off (`agentRules: false`, `experimental.agentUpgrade: false`), so
  the file keeps exactly the text of `06-tooling.md` §6.4.
