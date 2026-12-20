# 06 · Tooling

This chapter fixes the tools of the Tenure repository: how platforms and packages are pinned and which ones are installed, the TypeScript and .NET lint and format configuration, the Git hooks and the single `pnpm verify` command that replace CI, the root scripts, the guardrail files that AI coding agents read, and repository hygiene. Read it before your first change to the tooling. The folder tree it refers to is defined in [`05-architecture.md`](05-architecture.md); the tests that `pnpm verify` runs are defined in [`07-testing.md`](07-testing.md).

Requirement prefixes: `VER` for versions, `TOOL` for tools and rules, `AGENT` for the agent guardrail files.

There is no CI, by decision (goal G12). The Git hooks and `pnpm verify` described here are therefore the only gate between a change and the main branch. Every rule below says what it catches, because a reader who knows why a rule exists can apply it to a case this chapter did not list.

## 1. Versions

### 1.1 Rules

- **VER-01.** Every package and platform is pinned to an exact version in its manifest (no `^`, no `~`, no floating image tag such as `18-alpine` or `latest`). Exact pins make an install on any machine produce the same tree, which matters because nothing else (no CI) checks a fresh install.
- **VER-02.** The rule for choosing a version is "latest stable release" (goal G3): no preview, beta, release candidate, nightly or canary. The only exceptions are the dated ones in 1.6, each with the condition that ends it.
- **VER-03.** JavaScript versions are recorded in the `package.json` files and `pnpm-lock.yaml`; .NET package versions only in `Directory.Packages.props`; .NET tools in `.config/dotnet-tools.json`; the SDK only in `global.json`; Node.js only in `.node-version`; image tags only in the Dockerfiles and Compose files. Prose (including this chapter and `AGENTS.md`) never repeats a version, because prose drifts from manifests; the tables below name each tool and why it is there.
- **VER-04.** A version is changed only by an upgrade commit (`build(deps): …`) that changes the manifest and the lockfile together, and, when a major version changes configuration this chapter describes, this chapter too. `pnpm verify` must pass on that commit.
- **VER-05.** pnpm holds back very new releases: `minimumReleaseAge: 4320` (three days, in minutes) in `pnpm-workspace.yaml`. A version younger than that at install time is a reason to wait, not to lower the setting. This protects against a compromised release that is pulled within hours of publication.
- **VER-06.** Before an upgrade, check the latest stable version with `npm view <package> version` (run from a directory outside any repository) or the NuGet flat-container index (`https://api.nuget.org/v3-flatcontainer/<id>/index.json`). A new major is read against this chapter before it is taken, because a major can change configuration this chapter relies on.

### 1.2 Platforms and images

| Item | Where it is pinned | Note |
|---|---|---|
| .NET SDK | `global.json` | .NET 11 and C# 15. |
| ASP.NET Core runtime | Dockerfile, `Directory.Packages.props` (framework packages) | Take 11.0.x patches as they ship. |
| Node.js | `.node-version`; `engines.node` in the root `package.json` | The active LTS line. Node 26 ships **no Corepack**: install pnpm with `npm install -g pnpm@<version>`, the version of the root `package.json` `packageManager` field. |
| pnpm | root `package.json` `packageManager` field | |
| PostgreSQL | Compose files, test configuration | Dated exception, see 1.6. |
| TypeScript | `apps/web/package.json` | TypeScript 7, the native compiler; no JavaScript compiler API (decision D49). |
| Next.js | `apps/web/package.json` | Runs the project's own `tsc` during `next build`. |
| React, React DOM | `apps/web/package.json` | |
| Tailwind CSS | `apps/web/package.json` | Configuration in CSS (`@theme`); no `tailwind.config.*`. |
| Image: API build | `apps/api/Dockerfile`, by tag and digest | The .NET SDK on Alpine, as in the image table of [`08-self-hosting.md`](08-self-hosting.md), which owns the Dockerfiles. |
| Image: API runtime | `apps/api/Dockerfile`, by tag and digest | The ASP.NET Core `-extra` image on Alpine, which already carries ICU and time-zone data, as TOOL-23 requires; no package is installed on top. |
| Image: web build and runtime | `apps/web/Dockerfile`, by tag and digest | Node.js on Alpine. |
| Image: PostgreSQL | `compose.yaml`, `compose.dev.yaml`, test container | Mount the volume at `/var/lib/postgresql` (PostgreSQL 18+ images keep a version-specific data directory below it). |
| Image: mail catcher | `compose.dev.yaml` | Mailpit, for development only. |
| gitleaks (secret scanner, a standalone binary) | `CONTRIBUTING.md` (install instruction); the hook checks the major version | Not an npm or NuGet package; each contributor installs it once. |

### 1.3 Frontend runtime packages (`apps/web/package.json` → `dependencies`)

| Package | Purpose |
|---|---|
| `next` | framework |
| `react`, `react-dom` | UI runtime |
| `@tanstack/react-query` | server-state cache; Orval generates its query options and hooks |
| `@tanstack/react-table` | headless tables behind the one shared `DataTable` (v9 API only; never `useLegacyTable`) |
| `react-hook-form` | forms |
| `@hookform/resolvers` | zod resolver for forms |
| `zod` | form schemas (v4 API: `z.email()`, `error` option) |
| `nuqs` | table and filter state in the URL |
| `radix-ui` | the single Radix package the UI kit's components import |
| `class-variance-authority` | component variants |
| `clsx` | class joining (inside `cn`) |
| `tailwind-merge` | class conflict resolution (inside `cn`) |
| `tw-animate-css` | the enter and exit animations the UI kit's components expect |
| `@solar-icons/react` | the one icon library, linear set, imported per icon (D85, [`10-interface.md`](10-interface.md) UI-17) |
| `sonner` | toasts (the one notify helper) |
| `next-themes` | light and dark theme with the two-way toggle |
| `cmdk` | command search |
| `react-day-picker` | date picker inside the UI kit's Calendar |
| `recharts` | dashboard charts, loaded lazily |
| `react-d3-tree` | organization chart, loaded lazily |
| `server-only` | marks `src/lib/session/get-session.ts` and other server-only modules so a client import fails the build |

### 1.4 Frontend development packages (`devDependencies`)

| Package | Purpose | Where |
|---|---|---|
| `typescript` | type-checking (`tsc`) | `apps/web` |
| `@types/node` | Node types | `apps/web` |
| `@types/react` | React types | `apps/web` |
| `@types/react-dom` | React DOM types | `apps/web` |
| `@tailwindcss/postcss` | Tailwind's PostCSS plugin | `apps/web` |
| `postcss` | CSS pipeline | `apps/web` |
| `oxlint` | linter | `apps/web` |
| `oxlint-tsgolint` | type-aware lint backend; bundles the TypeScript 7 checker (its version is the TypeScript version plus a patch number) | `apps/web` |
| `eslint-plugin-boundaries` | folder-boundary rule, loaded into Oxlint as a JavaScript plugin | `apps/web` |
| `eslint-import-resolver-typescript` | resolves the `@/*` alias for `eslint-plugin-boundaries` (TOOL-13) | `apps/web` |
| `oxfmt` | formatter with built-in Tailwind class sorting | root |
| `orval` | generates the typed API client and TanStack Query options from `contracts/openapi.json` | `apps/web` |
| `knip` | unused files, exports and dependencies | `apps/web` |
| `vitest` | unit and component tests | `apps/web` |
| `vite` | Vitest's required peer | `apps/web` |
| `happy-dom` | DOM for the few component tests that opt in | `apps/web` |
| `@testing-library/react` | component tests | `apps/web` |
| `@testing-library/dom` | peer of the above | `apps/web` |
| `@testing-library/user-event` | user interaction in component tests | `apps/web` |
| `@playwright/test` | the end-to-end runner (Chromium only) for the journeys of [`07-testing.md`](07-testing.md) section 8 | `apps/web` |
| `lefthook` | Git hook runner | root |
| `@commitlint/cli` | commit-message check | root |
| `@commitlint/config-conventional` | Conventional Commits preset | root |

The UI kit's primitives in `src/components/ui/` were added with the shadcn CLI and are owned by the repository; the CLI is not a dependency.

Not installed, by decision: `babel-plugin-react-compiler` (the React Compiler stays off because it slows every build and Next.js itself leaves it off by default; turning it on later is a one-line change), any ESLint or Prettier package other than the plugin and resolver Oxlint loads (the two rows above; there is no route back to ESLint, decision D71), `msw` (component tests receive data as props), `@tanstack/react-virtual` (lists are paged on the server).

### 1.5 Backend packages (`Directory.Packages.props`) and .NET tools

All `Microsoft.*`, Npgsql and naming-convention packages move together with the .NET version.

| Package | Purpose |
|---|---|
| `Microsoft.AspNetCore.OpenApi` | OpenAPI 3.1 document |
| `Microsoft.Extensions.ApiDescription.Server` | writes the OpenAPI document to `contracts/openapi.json` at build time |
| `Microsoft.EntityFrameworkCore` | data access (named query filters) |
| `Microsoft.EntityFrameworkCore.Design` | migrations tooling; `PrivateAssets=all` |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | PostgreSQL provider |
| `EFCore.NamingConventions` | snake_case table and column names |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | accounts, password hashing, security stamp, cookie session |
| `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore` | keeps cookie-protection keys in the database across restarts |
| `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` | readiness check |
| `MailKit` | optional SMTP sending (decision D56) |
| `Scalar.AspNetCore` | interactive API reference, mapped only when its flag is on (decision D54) |
| `ClosedXML` | Excel export and the employee import template and parser (decisions D45, D68: import accepts `.xlsx` only) |
| `Meziantou.Analyzer` | analyzer (global package reference) |
| `Microsoft.CodeAnalysis.BannedApiAnalyzers` | banned-API list (global package reference) |
| `xunit.v3` | test framework on Microsoft Testing Platform |
| `Microsoft.AspNetCore.Mvc.Testing` | `WebApplicationFactory` |
| `Testcontainers.PostgreSql` | starts PostgreSQL for tests when no server is given |
| `Microsoft.Extensions.TimeProvider.Testing` | `FakeTimeProvider` |

.NET local tools (`.config/dotnet-tools.json`, restored with `dotnet tool restore`):

| Tool | Purpose |
|---|---|
| `csharpier` | C# and project-file formatter |
| `dotnet-ef` | migrations and the pending-model-changes check |

**TOOL-01.** The licence of a transitive dependency can change on a minor bump. `ClosedXML` accepts `SixLabors.Fonts` `[1.0.0, 3.0.0)` and NuGet resolves 1.0.0 (Apache-2.0); versions 2.0.0 and later carry a licence that requires acceptance and do not fit an MIT project. Never raise `SixLabors.Fonts` past 1.x. Never add `MediatR` 13 or later (reciprocal or commercial licence), `FluentAssertions` 8 or later (non-commercial licence), `AutoMapper` (licence requires acceptance) or `ua-parser-js` 2 (AGPL). Before adding any new dependency, read the licence field of the exact version.

### 1.6 Dated exceptions to "latest stable"

| # | Exception | Dated | Why | Revisit when |
|---|---|---|---|---|
| **VER-07** | **PostgreSQL 18, not 19** (19.0 was released 2026-11-19), everywhere: the self-host Compose file, development, tests and the hosted demo. | 2026-12-03 (decision D50) | The hosted demo's database runs PostgreSQL 18, and the tested version must be the hosted version. | The hosted demo's database moves to 19. Then move every pin in one commit and run `pnpm verify`. No SQL may use a feature that exists only in 19 in the meantime. |
| **VER-08** | **Features of the TypeScript 7 toolchain that are outside a stable guarantee:** Oxlint's JavaScript plugins (used for the folder-boundary rule and the local `tenure` rules) are documented as **alpha**; Oxlint's type-aware rules are outside its semantic versioning; `typescript/no-unnecessary-condition` is in Oxlint's `nursery` category; Oxfmt is a 0.x release (tagged `latest`). | 2026-12-03 (decision D59) | TypeScript 7 has no JavaScript compiler API, so typed ESLint (`typescript-eslint`) and the generators that need the API cannot run on it (decision D49). These are the tools that do. | Oxlint declares JavaScript plugins stable and brings its type-aware rules under semantic versioning. Until then pin `oxlint`, `oxlint-tsgolint` and `oxfmt` exactly and upgrade them together, deliberately, with the lint self-test (TOOL-41) green. |

### 1.7 What replaces dropped dependencies

Only where an implementer would otherwise reach for the replaced library.

| Do not add | Use instead |
|---|---|
| `axios`, hand-written `fetch` wrappers, hand-written API types | the Orval-generated client and query options in `apps/web/src/lib/api/generated/` |
| `zustand` or any client state store | the session read on the server; component state; URL state through `nuqs` |
| `@radix-ui/react-*` single packages | `radix-ui` |
| `tailwindcss-animate` | `tw-animate-css` |
| `framer-motion` | CSS transitions ([`10-interface.md`](10-interface.md) PERF-07: no animation library) |
| `vaul` | the UI kit's Sheet |
| `@tanstack/react-virtual` | server-side paging |
| `exceljs`, `xlsx`, `papaparse`, `jspdf` | server-side export through ClosedXML (Excel) and plain CSV writing in the API; PDF is a print stylesheet (decision D45) |
| `uuid` | `crypto.randomUUID()` |
| `@sentry/*`, `next-pwa`, any analytics or telemetry SDK | nothing: no third-party telemetry and no service worker |
| `resend`, `react-email`, any mail SDK in the browser | email is sent only by the API through MailKit (decision D56) |
| `@react-oauth/google`, `@azure/msal-browser` | nothing: sign-in is email and password only (decision D8) |
| `MediatR` | a plain handler method called from its endpoint |
| `Serilog.*` | the built-in JSON console logger |
| `FluentValidation` | built-in Minimal API validation with data annotations; cross-field rules in the handler |
| `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.IdentityModel.*` | the ASP.NET Core Identity application cookie |
| `Microsoft.Extensions.Caching.Hybrid` or any cache in front of an access-checked query | nothing; a demo-sized database does not need one, and a cache keyed without the caller's access leaks data |
| `AWSSDK.S3` | the disk-backed file store (decision D23) |
| `Respawn` | one organization per test (see [`07-testing.md`](07-testing.md)) |
| `FluentAssertions`, `Shouldly`, `NSubstitute`, `Moq` | xUnit's built-in `Assert`; one hand-written in-memory fake per external port (mail, file store) |
| `CsvHelper` | not needed: CSV export is written without a library, and employee import accepts `.xlsx` only (decision D68) |
| `Bogus`, `@faker-js/faker` or any data-generation library | the hand-written demo story of [`09-demo.md`](09-demo.md) (SEED-01) |
| `Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio` | nothing; Microsoft Testing Platform runs the tests (`global.json`, TOOL-22) |

## 2. TypeScript toolchain

### 2.1 The tools and why each is there

| Tool | Job | Why this one |
|---|---|---|
| Oxlint + `oxlint-tsgolint` | lint, including type-aware rules | It runs the TypeScript 7 checker for typed rules and carries the React, Next.js, accessibility and import rules natively. Measured at about 1–2 s for a 400-file project, so it fits a pre-commit hook. |
| `eslint-plugin-boundaries` (as an Oxlint JavaScript plugin) | which folders may import which | Expresses an allow-list ("deny by default") of folder dependencies, which a list of forbidden patterns cannot. |
| Local plugin `tenure` (as an Oxlint JavaScript plugin) | right-to-left classes and three project rules | Twenty to fifty lines of syntactic checks; costs about 0.1 s. |
| Oxfmt | formatting and Tailwind class order | One tool for TS, TSX, JSON, CSS and Markdown, with built-in Tailwind sorting, so there is nothing to argue about in review. |
| `tsc` 7 (through `next build` and `pnpm typecheck`) | type-checking | The compiler is the strongest check there is; Next.js calls the project's own `tsc`. |
| Orval | typed client and TanStack Query options from the OpenAPI document | Works under TypeScript 7 (it does not use the compiler API), one package, no peer conflicts. |
| knip | unused files, exports and dependencies | Keeps dead code from growing back. |

**TOOL-02.** No ESLint, Prettier, `typescript-eslint`, Biome, Stylelint, `@hey-api/openapi-ts` or `openapi-typescript` is installed. The last two crash on TypeScript 7; the others duplicate a tool above. There is no route back to ESLint (decision D71); 2.9 says what replaces a rule that stops working.

### 2.2 TypeScript configuration (`apps/web/tsconfig.json`)

**TOOL-03.** The compiler options are, beyond what `next build` writes into the file itself:

| Option | Value | Catches |
|---|---|---|
| `strict` | `true` | null and implicit-`any` errors |
| `noUncheckedIndexedAccess` | `true` | reading an array element or record key that may not exist |
| `noImplicitOverride` | `true` | accidental overrides |
| `noFallthroughCasesInSwitch` | `true` | missing `break` |
| `noImplicitReturns` | `true` | a branch that forgets to return |
| `verbatimModuleSyntax` | `true` | type-only imports that would be emitted as runtime imports |
| `exactOptionalPropertyTypes` | `false` | left off: the generated client and the UI kit's primitives are not written for it, and an agent would lose loops fighting it |
| `moduleResolution` / `module` | `bundler` / `esnext` | as Next.js expects |
| `paths` | `{ "@/*": ["./src/*"] }` (no `baseUrl`) | one import root |
| `incremental` | `true` | faster repeated checks |

Generated files (`src/lib/api/generated/**`) are type-checked like any other file: a generated file that does not compile means the contract and the client disagree, and that must fail.

**TOOL-04.** `next.config.ts` sets `typedRoutes: true`, so a link to a route that does not exist is a type error. `pnpm typecheck` runs `next typegen` before `tsc --noEmit`, because the route types are generated files that `tsc` alone does not create. If a Next.js upgrade removes `next typegen`, `pnpm typecheck` runs `next build` instead and the budget in 4.4 is re-measured.

### 2.3 Oxlint configuration (`apps/web/.oxlintrc.json`)

**TOOL-05.** Oxlint runs with type-aware rules on (`"options": { "typeAware": true }`), native plugins `typescript`, `react`, `jsx-a11y`, `nextjs`, `import`, `unicorn`, and JavaScript plugins `eslint-plugin-boundaries` and `./tools/lint/tenure-plugin.mjs`. It is run with `--deny-warnings`; every rule below is at **error**, because a warning that fails nothing is ignored by people and agents alike.

**TOOL-06.** Rule categories:

| Category | Level | Reason |
|---|---|---|
| `correctness` | error | code that is wrong |
| `suspicious` | error | code that is very likely wrong |
| `perf` | error | avoidable slow patterns; few and cheap to satisfy |
| `pedantic`, `style`, `restriction`, `nursery` | off as categories | too noisy as a whole; the useful rules are switched on one by one below |

**TOOL-07.** Type-aware rules, all at error:

| Rule | Catches |
|---|---|
| `typescript/no-floating-promises` | a promise nobody awaits, so its error is lost |
| `typescript/no-misused-promises` | a promise passed where a plain value or callback is expected (for example an async `onClick` whose rejection is swallowed) |
| `typescript/await-thenable` | `await` on a non-promise |
| `typescript/no-unnecessary-condition` | a condition that is always true or always false according to the types (nursery rule; see VER-08) |
| `typescript/no-unnecessary-type-assertion` | an `as` that changes nothing |
| `typescript/no-unsafe-assignment`, `no-unsafe-member-access`, `no-unsafe-call`, `no-unsafe-return`, `no-unsafe-argument` | an `any` leaking out of a library or a `JSON.parse` into typed code |
| `typescript/switch-exhaustiveness-check` | a `switch` over a union or enum that misses a case, which is how a new status silently falls through |

**TOOL-08.** Syntactic TypeScript and core rules, all at error:

| Rule | Setting | Catches |
|---|---|---|
| `typescript/no-explicit-any` | error | `any` written by hand |
| `typescript/ban-ts-comment` | `@ts-ignore` and `@ts-nocheck` banned; `@ts-expect-error` allowed only with a description | silent opt-outs |
| `typescript/no-non-null-assertion` | error | `!` hiding a possibly missing value; disable on a line only with a reason |
| `typescript/consistent-type-imports` | error | type imports written as value imports |
| `eslint/no-unused-vars` | error (arguments and caught errors starting with `_` exempt) | unused imports and variables |
| `eslint/no-console` | error | debugging output left in |
| `eslint/eqeqeq` | error | loose equality |
| `eslint/no-param-reassign` | error | mutation of arguments |
| `unicorn/filename-case` | `kebabCase` | mixed file naming; Next.js file names (`page.tsx`, `not-found.tsx`) are already kebab-case |
| `import/no-cycle` | error | import cycles |
| `import/no-default-export` | error, **off** for the files Next.js and tool configs require (`src/app/**/{page,layout,loading,error,not-found,global-error,template,default}.tsx`, `src/proxy.ts`, `*.config.{ts,mjs}`) | anonymous default exports that make search and refactoring harder |
| Every disable comment | must carry a reason after `--`; a bare disable is rejected by review and by `tenure/disable-needs-reason` | silent opt-outs |

**TOOL-09.** React, Next.js and accessibility rules, all at error:

- `react/rules-of-hooks`, `react/exhaustive-deps`, `react/jsx-key`, `react/no-danger`, `react/jsx-no-useless-fragment`, `react/no-array-index-key`, and Oxlint's React-Compiler-derived rules `react/set-state-in-effect`, `react/purity`, `react/refs`, `react/immutability`, `react/static-components`. They catch the effect and render mistakes that cause loops and stale UI, even though the compiler itself is off.
- Every `nextjs/*` rule Oxlint provides (21 of the 22 rules of Next.js's own ESLint plugin). Among them `nextjs/no-html-link-for-pages`; `nextjs/no-img-element` is off, because images from the API are plain `<img>` elements ([`04-security.md`](04-security.md) SEC-57).
- Every `jsx-a11y/*` rule Oxlint provides (37 rules), among them `alt-text`, `anchor-is-valid`, `click-events-have-key-events`, `no-static-element-interactions`, `label-has-associated-control`. The accessibility baseline in [`10-interface.md`](10-interface.md) depends on these.

**TOOL-10.** Size and complexity limits. These keep files small enough for an agent to read whole and keep components from growing into 500-line files.

| Rule | Limit | Applies to |
|---|---|---|
| `eslint/max-lines` | 300 lines, blank lines and comments not counted | every `.ts` and `.tsx` file except generated files and tests |
| `eslint/max-lines-per-function` | 80 lines, blank lines and comments not counted | same |
| `eslint/complexity` | 12 | same |
| `eslint/max-depth` | 4 | same |
| `eslint/max-params` | 4 (pass an object beyond that) | same |

If the pinned Oxlint does not provide one of these rules, TOOL-21 applies: it is replaced with a focused source test (for example a Vitest test that counts each file's non-blank, non-comment lines for `max-lines`) and the replacement is recorded in a decision (D71). It does not add a second linter.

**TOOL-11.** Generated and vendored files are not linted: `src/lib/api/generated/**`, `.next/**`, `next-env.d.ts`, `tools/lint/fixtures/**` (linted only by the self-test, TOOL-41). The UI kit's primitives in `src/components/ui/**` **are** linted (they are copied into the repository and owned by it), with `max-lines` and `max-lines-per-function` off for that folder only, because some primitives are long by nature.

### 2.4 Folder boundaries

**TOOL-12.** The web app's source folders may import only as the import table of [`05-architecture.md`](05-architecture.md) WEB-31 allows. That table is the source; this one restates it rule for rule, and the boundaries configuration is written from it. Anything not listed is forbidden (deny by default).

| From | May import |
|---|---|
| `src/app/**` (routes, layouts) | `src/app/**`, `src/features/*`, `src/components/ui/**`, `src/components/shared/**`, `src/components/layout/**`, `src/lib/**` except `src/lib/api/generated/**` |
| `src/features/<name>/**` | the same feature `src/features/<name>/**`, `src/components/ui/**`, `src/components/shared/**`, `src/lib/**` including `src/lib/api/generated/**`; **not** another feature and **not** `src/components/layout/**` |
| `src/components/ui/**` (primitives) | `src/components/ui/**`, `src/lib/utils.ts` only |
| `src/components/shared/**` | `src/components/ui/**`, `src/components/shared/**`, `src/lib/**` except `src/lib/api/generated/**` |
| `src/components/layout/**` | `src/components/ui/**`, `src/components/shared/**`, `src/components/layout/**`, `src/lib/**` including `src/lib/api/generated/**` |
| `src/lib/**` | `src/lib/**`; only `src/lib/api/**` may import `src/lib/api/generated/**` |
| `src/lib/api/generated/**` | `src/lib/api/fetcher.ts` only (the mutator the generator is told to use) |

Why: a feature that imports another feature couples two modules, so a change to one breaks the other; a shared component that imports the generated client stops being reusable and starts fetching on its own; a primitive that imports anything above it is no longer a primitive. A component two features need goes to `src/components/shared/`; data two features need comes from the generated client, which every feature may use. There are no barrel (`index.ts`) files, so a path always names the file it means.

**TOOL-13.** The rule is `boundaries/dependencies` from `eslint-plugin-boundaries`, loaded as an Oxlint JavaScript plugin, with `default: "disallow"`, the elements `app`, `feature` (capturing the folder name), `ui`, `shared`, `layout`, `lib`, `generated`, and one allow policy per row of TOOL-12 (`feature` may import `feature` only when the captured names are equal). The plugin needs an import resolver to report anything; it must resolve the `@/*` alias as well as relative paths. The lint self-test (TOOL-41) proves both: a fixture that imports another feature through `@/features/…` and one that does it through `../../` must each produce an error. The resolver is `eslint-import-resolver-typescript`, configured in the plugin's `import/resolver` setting with the web app's `tsconfig.json`; if it does not load under Oxlint, the TOOL-21 row "JavaScript plugins break" applies.

**TOOL-14.** In addition, `eslint/no-restricted-imports` (native, no plugin) bans these imports everywhere in the web app, so that the most common mistakes fail even if the JavaScript plugin ever stops loading: `axios`, `zustand`, `framer-motion`, `motion`, `@radix-ui/*` (use `radix-ui`), `react-day-picker` and `@daypicker/react` outside `src/components/ui/calendar.tsx`, `recharts` and `react-d3-tree` outside the one lazily loaded wrapper file each, and the pattern `@/features/*/**` from inside `src/components/**` and `src/lib/**`.

### 2.5 Right-to-left rule and the local plugin

The product is English only but must be ready for right-to-left languages (decision D5): no class may encode "left" or "right".

**TOOL-15.** The rule `tenure/logical-classes` reports any Tailwind class in the table below, with or without variants (`hover:`, `md:`, `dark:`, `group-data-[x]:`, the `!` important prefix) and with or without a negative sign, inside JSX `className` strings, template literals, and the arguments of `cn(…)`, `cva(…)` and `clsx(…)`. Each report names the replacement.

| Forbidden (physical) | Use (logical) |
|---|---|
| `ml-*`, `mr-*` | `ms-*`, `me-*` |
| `pl-*`, `pr-*` | `ps-*`, `pe-*` |
| `left-*`, `right-*` | `start-*`, `end-*` (`inset-x-*` for both sides) |
| `text-left`, `text-right` | `text-start`, `text-end` |
| `float-left`, `float-right`, `clear-left`, `clear-right` | `float-start`, `float-end`, `clear-start`, `clear-end` |
| `border-l`, `border-r`, `border-l-*`, `border-r-*` | `border-s`, `border-e`, `border-s-*`, `border-e-*` |
| `rounded-l*`, `rounded-r*`, `rounded-tl*`, `rounded-tr*`, `rounded-bl*`, `rounded-br*` | `rounded-s*`, `rounded-e*`, `rounded-ss*`, `rounded-se*`, `rounded-es*`, `rounded-ee*` |
| `scroll-ml-*`, `scroll-mr-*`, `scroll-pl-*`, `scroll-pr-*` | `scroll-ms-*`, `scroll-me-*`, `scroll-ps-*`, `scroll-pe-*` |
| `origin-*-left`, `origin-*-right`, `origin-left`, `origin-right` | a centred origin, or a direction taken from the component's `side` |
| `space-x-*` (reverses wrongly in right-to-left) | `gap-*` on a flex or grid parent |

Allowed despite naming a direction, because they are symmetric: `inset-x-*`, `mx-*`, `px-*`, `border-x-*`, `left-1/2` together with `-translate-x-1/2` for exact centring (prefer `inset-x-0 mx-auto`). `translate-x-*` is allowed only in that centring pair and inside the UI kit's primitives, where slide direction comes from the `side` prop. Icons that mean forward, back, next or previous carry `rtl:rotate-180`; this is checked in review, not by the rule.

**TOOL-16.** The local plugin `apps/web/tools/lint/tenure-plugin.mjs` holds only **syntactic** rules, because Oxlint JavaScript plugins cannot use type information. It contains exactly these rules, each at error:

| Rule | Reports | Allowed in |
|---|---|---|
| `tenure/logical-classes` | the classes in TOOL-15 | — |
| `tenure/no-process-env` | any read of `process.env` | `src/lib/env.ts` (the one place configuration is read and validated) and the tool configuration files `*.config.ts` other than `next.config.ts`, which reads no environment variable ([`05-architecture.md`](05-architecture.md) WEB-14) |
| `tenure/no-use-server` | a `"use server"` directive | nowhere: there are no server actions; all writes go through the API |
| `tenure/no-direct-fetch` | a call to the global `fetch` | `src/lib/api/fetcher.ts`; the two server-side reads of [`05-architecture.md`](05-architecture.md) WEB-21, `src/lib/session/get-session.ts` and `src/lib/session/get-instance.ts`; and the `/api/v1/*` forwarding route handler `src/app/api/v1/[...path]/route.ts` (WEB-15) |
| `tenure/disable-needs-reason` | an `oxlint-disable` comment with no `-- reason` | — |

The plugin is one file with one regular expression per rule set and an AST visitor over string literals, template elements, directives, member expressions and comments. It has no dependencies. Adding a rule to it is a change to this chapter first.

### 2.6 Formatting (`.oxfmtrc.json` at the repository root)

**TOOL-17.** Oxfmt formats every `ts`, `tsx`, `js`, `mjs`, `json`, `jsonc`, `css` and `md` file in the repository with these settings: `printWidth` 100, double quotes, semicolons, trailing commas everywhere, two-space indent, and `sortTailwindcss` with `stylesheet: "apps/web/src/app/globals.css"` and `functions: ["cn", "cva", "clsx"]`. It ignores `contracts/openapi.json` (written by the build; reformatting it would make the drift check fail), `apps/web/src/lib/api/generated/**` (written by Orval), `pnpm-lock.yaml`, `.next/`, `bin/`, `obj/`, `node_modules/`, and `docs/spec/**` is formatted like any other Markdown. Import order is not enforced; the formatter keeps the order written.

**TOOL-18.** YAML files (`lefthook.yml`, `pnpm-workspace.yaml`, Compose files) are not formatted by a tool; `.editorconfig` covers their indentation. This is a known gap and accepted: there are five of them.

### 2.7 API client generation (Orval)

**TOOL-19.** `apps/web/orval.config.ts` defines one output: input `../../contracts/openapi.json`; `client: "react-query"`; `httpClient: "fetch"`; `mode: "tags-split"` (one folder per OpenAPI tag, which is one per API module, so two changes to different modules rarely touch the same generated file); target `src/lib/api/generated/`; `override.mutator` pointing to `apiFetch` in `src/lib/api/fetcher.ts` (same origin, `credentials: "same-origin"`, `Content-Type` and `Accept` plus the headers the generated call passes, such as `Idempotency-Key`, and a ProblemDetails response turned into the typed `ApiError` of `src/lib/api/problem.ts`; defined in [`05-architecture.md`](05-architecture.md) API-73); query options generated (`getXQueryOptions`) as well as hooks; `clean: true` so removed operations disappear. How the data layer uses this output is defined in [`05-architecture.md`](05-architecture.md).

**TOOL-20.** The generated files, `contracts/openapi.json` and the permission golden file of [`07-testing.md`](07-testing.md) TEST-24 are committed and never edited by hand. When two branches both change them, the conflict is resolved by regenerating (`pnpm gen:api`), never by merging the text. The drift check (step 6a of TOOL-40) fails when either file differs from what the current code generates.

### 2.8 What is weaker than a typed ESLint setup, and how each gap is covered

| Gap | Cover |
|---|---|
| Next.js rule `no-location-assign-relative-destination` is not in Oxlint (1 of 22). | Accepted: `window.location` assignments are rare; review catches them, and `typedRoutes` covers `Link` targets. |
| A few of `typescript-eslint`'s type-aware rules have no Oxlint equivalent. | Accepted. Every rule this chapter requires is configured and reports its fixture in the lint self-test (TOOL-41); a required rule that went missing would be replaced as TOOL-21 says. |
| JavaScript plugins cannot use type information. | Every local rule is syntactic (TOOL-16). Rules that need types use the native type-aware rules. |
| JavaScript plugins are alpha and type-aware rules are outside semantic versioning; a silent regression would let violations through. | Exact pins (VER-08) and the lint self-test (TOOL-41), which fails if any configured rule stops reporting its fixture. |
| No Next.js-specific code frames for type errors; no Next.js editor plugin (TypeScript 7 has no plugin API). | Accepted. `tsc` diagnostics are plain but complete; typed routes still work. |
| No Prettier plugin ecosystem. | Nothing beyond Tailwind class sorting is needed, and Oxfmt has it built in. |
| No YAML formatting (TOOL-18), no import sorting. | Accepted as cosmetic. |
| `eslint-plugin-boundaries` depends on an import resolver under Oxlint. | The native `no-restricted-imports` bans in TOOL-14 cover the most common boundary mistakes independently, and the self-test proves the plugin reports. |

### 2.9 Fallbacks

**TOOL-21.** There is no fallback to typed ESLint: no `eslint`, `typescript-eslint`, `eslint-config-next` or TypeScript 6 alias is ever installed (decision D71, which amends D59). Fall back only on one of these triggers, recorded with evidence in a decision record before switching:

1. `oxlint-tsgolint` crashes on the real codebase, or reports a false positive that cannot be fixed by a configuration change, on more than one occasion in a week.
2. An Oxlint upgrade breaks JavaScript plugins and no pinned version works with the rest of the toolchain.
3. The lint self-test cannot be made to pass on the pinned versions.

The fallbacks, from lightest to heaviest:

| Trigger | Fallback |
|---|---|
| JavaScript plugins break (trigger 2) | Keep Oxlint for everything native. Move `tenure/logical-classes` into a `verify` step that runs a `git grep -nE` over `apps/web/src` with the TOOL-15 patterns; move boundaries to native `no-restricted-imports` with one `overrides` entry per feature folder. |
| A type-aware rule, or any other required rule, does not work under the pinned Oxlint (trigger 1 or 3) | Keep Oxlint's native rules and `tsc` 7. Turn that one rule off and replace it with a focused unit or source test (a Vitest test over the files it guarded, like TOOL-41's), or with a native `no-restricted-imports` ban where the rule guarded imports. Record the rule, the replacement and the reason in a decision (D71). |
| Oxfmt mis-formats a file type | Prettier 3.10.2 with `prettier-plugin-tailwindcss` 0.8.1 for that file type only. |
| Orval fails on a new contract feature | Kubb 5.29.4 with its TypeScript, fetch and TanStack Query plugins (re-verify versions first). |
| The `tsc` call inside `next build` misbehaves | `typescript.ignoreBuildErrors: true` in `next.config.ts`; `pnpm typecheck` in `verify` then remains the type gate. |

A fallback is a decision-record change (for a lint rule, decision D71 says so). It is never applied silently by an implementer.

## 3. .NET toolchain

### 3.1 Files at the repository root

The .NET solution files sit at the repository root so that `dotnet` and `pnpm` commands both run from there and the shared build settings apply to every project by position.

**TOOL-22.** `global.json`:

```json
{
  "sdk": { "version": "11.0.101", "rollForward": "latestFeature" },
  "test": { "runner": "Microsoft.Testing.Platform" }
}
```

The `test` entry makes `dotnet test` run the xUnit v3 projects natively on Microsoft Testing Platform, which starts faster than the older VSTest host and changes the filter syntax (see [`07-testing.md`](07-testing.md)).

**TOOL-23.** `Directory.Build.props` sets, for every project:

| Property | Value | Why |
|---|---|---|
| `TargetFramework` | `net11.0` | one framework |
| `Nullable` | `enable` | null errors at compile time |
| `ImplicitUsings` | `enable` | ecosystem default |
| `TreatWarningsAsErrors` | `true` | a warning nobody fails on is ignored |
| `EnforceCodeStyleInBuild` | `true` | the `.editorconfig` code-style rules (IDE…) fail the build, not only the editor |
| `AnalysisLevel` | `latest-recommended` | the built-in analyzers' recommended set |
| `GenerateDocumentationFile` | `true`, with `CS1591` (missing XML comment) suppressed | required for the unused-`using` rule (IDE0005) to run in a build; nobody is required to write XML comments |
| `Deterministic` | `true` | reproducible builds |
| `InvariantGlobalization` | `false` | organization time zones and culture-aware formatting of exports need ICU; the runtime image must therefore carry ICU and time-zone data (see [`08-self-hosting.md`](08-self-hosting.md)) |
| `RestorePackagesWithLockFile` | `true` | `packages.lock.json` per project, committed; `verify` restores in locked mode so a silent version change fails |
| `NuGetAudit` / `NuGetAuditMode` / `NuGetAuditLevel` | `true` / `all` / `moderate` | a package with a known vulnerability of moderate or higher severity, direct or transitive, fails the build |
| analyzer files | `BannedSymbols.txt` added as `AdditionalFiles` | the banned-API list (TOOL-26) |

**TOOL-24.** `Directory.Packages.props` turns on central package management (`ManagePackageVersionsCentrally`, plus `CentralPackageTransitivePinningEnabled` so a pinned version also wins for transitive references) and holds every version in 1.5. `Meziantou.Analyzer` and `Microsoft.CodeAnalysis.BannedApiAnalyzers` are `GlobalPackageReference` items, so every project gets them without a line in its own project file. A project file never carries a `Version` attribute.

**TOOL-25.** There are exactly two projects, listed in `Tenure.slnx`: the API and its one test project. Adding a project needs a decision record (the structure is fixed in [`05-architecture.md`](05-architecture.md)).

### 3.2 Banned APIs (`BannedSymbols.txt`)

**TOOL-26.** `Microsoft.CodeAnalysis.BannedApiAnalyzers` reports any use of the symbols below as error `RS0030`. The list contains every symbol [`04-security.md`](04-security.md) bans (ISO-10, ISO-11, ISO-15, SEC-72) plus the ones this chapter adds; when 04 changes its list, this table and `BannedSymbols.txt` change with it. Each line of the file carries its reason after the `;`, because the analyzer prints it in the error. Symbols use the analyzer's documentation-ID format; a new entry is checked to fire, with a throwaway use that is not committed, because a mistyped ID bans nothing and says nothing.

| Banned | Use instead | Why |
|---|---|---|
| `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow` | the injected `TimeProvider` | tests must control time, and every demo date is computed from the provisioning day |
| `EntityFrameworkQueryableExtensions.IgnoreQueryFilters` (every overload) | nothing; the allow-listed files suppress `RS0030` on the one line with a reason | the organization filter is the isolation boundary; bypassing it is allowed only in the few places [`04-security.md`](04-security.md) lists |
| Every raw-SQL API: `FromSql*`, `SqlQuery*`, `ExecuteSql*` (all overloads, interpolated forms included) | LINQ; the allow-listed files of TOOL-27 only | raw SQL bypasses the organization filter and is how injection happens ([`04-security.md`](04-security.md) ISO-10) |
| Bulk operations `ExecuteUpdate`, `ExecuteDelete` (and their async forms) | load, change and save through the context; the allow-listed files of TOOL-27 only | they skip the save interceptor that stamps the organization ([`04-security.md`](04-security.md) ISO-10) |
| `IMemoryCache`, `IDistributedCache`, `HybridCache`, the output-caching and response-caching middlewares (`AddOutputCache`, `UseOutputCache`, `AddResponseCaching`, `UseResponseCaching`) | nothing; no organization data is cached | a cache keyed without the caller's organization and access leaks data ([`04-security.md`](04-security.md) ISO-15) |
| `DbContextOptionsBuilder.EnableSensitiveDataLogging` (outside the test project) | nothing | it writes parameter values, including personal and pay data, to the log ([`04-security.md`](04-security.md) SEC-72) |
| `System.Console` (the type, so every `Console.Write*`) | `ILogger<T>`; a console command's result (for example the link `reset-link` prints) goes through `Common/Hosting/ConsoleOutput.cs` (TOOL-27) | structured logs on stdout; console writes bypass levels and may leak values ([`04-security.md`](04-security.md) SEC-72) |
| `Task.Wait()` (every overload), `Task<T>.Result`, `Task.WaitAll`, `Task.WaitAny` | `await` | blocking on async code starves the thread pool under load |
| `HttpClient` constructors | `IHttpClientFactory` | socket exhaustion; and the product makes no third-party calls, so a new client is itself a signal to stop and ask |
| `Environment.GetEnvironmentVariable` (every overload) | bound and validated options | configuration is read once, in one place, and validated at start |

**TOOL-27.** A source test (part of `EndpointMetadataTests`, [`04-security.md`](04-security.md) ISO-17) fails when `RS0030` is suppressed, or `IgnoreQueryFilters` or another symbol of ISO-10 appears, in any file outside the allow-list file `apps/api/tests/Tenure.Api.Tests/Architecture/allowed-filter-bypass.txt`. The allow-list holds exactly these files: the ones [`04-security.md`](04-security.md) permits (the row-lock and counter file `Common/Persistence/RowLocks.cs` of ISO-15, the files of the responsibilities listed in ISO-11, and `Common/Persistence/MigrateCommand.cs`, which runs the audit-table privilege statement of [`08-self-hosting.md`](08-self-hosting.md) HOST-47 and is listed in ISO-11); and `Common/Hosting/ConsoleOutput.cs`, the one file that writes a console command's result to standard output ([`05-architecture.md`](05-architecture.md) API-02), whose suppression covers `System.Console` only. Each suppression in those files carries its reason. This closes the gap that a `#pragma` could otherwise open silently.

### 3.3 Analyzers and code style (`.editorconfig`)

**TOOL-28.** With `TreatWarningsAsErrors`, every analyzer diagnostic at warning level fails the build. The `.editorconfig` sets these severities beyond the defaults (rule ids must be checked against each analyzer's own rule list for the pinned version before they are committed, because analyzer ids are easy to confuse):

| Rule | Severity | Reason |
|---|---|---|
| `IDE0005` unused `using` | error | noise |
| `IDE0161` file-scoped namespace | error | one style |
| `IDE0130` namespace matches folder | error | a type's location and namespace agree, so a path finds it |
| `IDE0040` explicit accessibility modifiers | error | no guessing what is public |
| `IDE0055` formatting | none | CSharpier formats; two formatters would fight |
| `csharp_style_var_*` | `true:suggestion` | ecosystem habit; not worth failing a build |
| `CA1305` culture-specific formatting | error | an export or a date must not change with the server's culture |
| `CA1307`, `CA1309`, `CA1310` string comparison | error | explicit ordinal comparison; culture-sensitive comparison of codes is a bug |
| `CA2007` `ConfigureAwait` | none | ASP.NET Core has no synchronization context |
| `CA1062` validate public arguments | none | nullable reference types cover it |
| `CA1848` logger-message delegates | none | ceremony without measurable benefit at this scale |
| `CA1515` make types internal | none | endpoint, request and response types are public so the test project can use them |
| Meziantou `MA0004` (`ConfigureAwait`) | none | same reason as `CA2007` |
| Meziantou `MA0040` forward the `CancellationToken` | error | a cancelled request must stop its database work |
| Meziantou `MA0032` use an overload with a `CancellationToken` | error | same |
| Meziantou `MA0048` file name matches type name | none | a use-case file deliberately holds its request, response and handler together |
| All other Meziantou rules | their default severity | |

**TOOL-29.** Nullable reference types are on everywhere, including tests. The null-forgiving operator `!` is allowed only where the compiler cannot know a value is set (for example EF navigation properties after `Include`); each use carries a short comment.

**TOOL-30.** Roslynator, StyleCop and SonarAnalyzer are not added: they overlap the built-in analyzers and Meziantou and slow every build.

### 3.4 Formatter

**TOOL-31.** CSharpier, run as a local dotnet tool (`dotnet csharpier format <paths>` and `dotnet csharpier check .`), never as an MSBuild package, so a build never rewrites files. `.csharpierrc.json` sets `printWidth` 100. It formats `.cs`, `.csproj` and `.props` files. `.editorconfig` holds `indent_size = 4` for C# so editors agree with it.

## 4. Git hooks and `pnpm verify` in place of CI

### 4.1 Principles

- **TOOL-32.** There is no CI and no GitHub Actions workflow (goal G12). The gate is: the pre-commit and commit-msg hooks on every commit, the pre-push hook on every push, and `pnpm verify` before any work is reported done or merged. Someone who does not push (an agent, for example) runs `pnpm verify` before reporting a change done.
- **TOOL-33.** Nobody passes `--no-verify`, sets `LEFTHOOK=0`, or deletes a hook. A hook that is too slow is made faster; it is not skipped. If a hook fails for a reason outside the change (for example gitleaks not installed), stop and fix the environment.
- **TOOL-34.** Lefthook installs the hooks automatically: the root `package.json` has `"prepare": "node scripts/prepare.mjs"`, so `pnpm install` runs `lefthook install` (into the repository's own `.git/hooks` when a global `core.hooksPath` is set; `CONTRIBUTING.md`) and `dotnet tool restore`. Hooks run the same commands on Windows, macOS and Linux; every script they call is a Node script under `scripts/`, never a shell script, so that a contributor on Windows runs the same gate.

### 4.2 The hooks (`lefthook.yml`)

| Hook | Runs | Time budget (warm) | Catches |
|---|---|---|---|
| `pre-commit` (staged files only) | In parallel: (a) `node scripts/secrets.mjs` → `gitleaks git --staged --redact --no-banner --config .gitleaks.toml`; (b) `node scripts/deny-list.mjs --staged`, which also rejects any staged file over 1 MB; (c) Oxfmt on staged `ts, tsx, js, mjs, json, jsonc, css, md` files, then Oxlint (`--deny-warnings`, type-aware) on the staged `apps/web` `ts, tsx` files, in that order (a piped group); (d) `dotnet csharpier format` on staged `cs, csproj, props` files. Formatters write and re-stage (`stage_fixed: true`). No tests, no build. | target 2 s, ceiling 5 s | secrets and private names before they enter history; unformatted files (fixed, not failed, because a failed check costs an agent a whole extra loop for a change the tool can make); lint errors in the touched TypeScript files |
| `commit-msg` | `commitlint --edit {1}`; then `node scripts/deny-list.mjs --message {1}` | under 1 s | a message that breaks the convention (4.3); a private name in a commit message |
| `pre-push` | `pnpm verify` (4.4), exactly; no second definition | as 4.4 | everything `verify` catches, for people who push |
| none | the packaging check of [`08-self-hosting.md`](08-self-hosting.md), and `pnpm e2e` (the journeys of [`07-testing.md`](07-testing.md) section 8) | minutes | run before a release tag |

**TOOL-35.** If typed lint on staged files ever pushes pre-commit over its 5 s ceiling (measured, not guessed), Oxlint in pre-commit drops `--type-aware` and the typed rules run in `verify` only. Nothing else moves out of a hook for speed.

**TOOL-36.** `scripts/secrets.mjs` fails with an install hint when `gitleaks` is missing or its major version is not 8, instead of silently passing, because a secret scanner that is not running looks exactly like one that found nothing. `.gitleaks.toml` extends gitleaks' default rules (`[extend] useDefault = true`) and adds the rules of [`04-security.md`](04-security.md) SEC-77: private keys, connection strings with a password segment, JWT-shaped strings, and assignments of a non-placeholder value to a key whose name contains `password`, `secret`, `token` or `apikey`. Its allow-list holds `pnpm-lock.yaml` and `**/packages.lock.json` (integrity hashes look like secrets) and, for any later false positive, one entry naming the file and the reason.

**TOOL-37.** The brand deny-list. Private names that must never appear in this public repository (for example names of real organizations and people, private domains or private infrastructure) are kept **outside** the repository, in the gitignored root file `.denylist.local` or, when it is set, in the file whose path the environment variable `TENURE_DENYLIST_FILE` names ([`04-security.md`](04-security.md) SEC-78) (one case-insensitive literal per line; `#` starts a comment). `scripts/deny-list.mjs` checks the added lines of staged files (`--staged`), a commit message (`--message <file>`), the working tree (`--tree`, used by `verify`, through `git grep`), or the whole history (`--history`, run before the repository is made public). The file is local and untracked: when no deny-list file exists the check prints one line saying so and passes, so a contributor without one is not blocked. The list itself is never committed, because committing it would publish exactly the names it protects.

### 4.3 Commit convention

**TOOL-38.** Commit messages follow Conventional Commits, checked by `commitlint` with `@commitlint/config-conventional` and these rules in `commitlint.config.mjs`:

- Header `type(scope): subject`, at most 72 characters. The subject is imperative, lower case, no trailing period. A breaking change adds `!` after the scope.
- Types: `feat`, `fix`, `refactor`, `perf`, `test`, `docs`, `build`, `chore`, `revert`.
- Scope is required (`scope-empty: never`) and must be one of the list below (`scope-enum`, error).
- A body, when present, explains why; lines at most 100 characters; blank line after the header. Trailers such as `Co-Authored-By:` are allowed.

**TOOL-39.** Scope list. The module scopes are not typed by hand: `commitlint.config.mjs` reads the module folder names under the API's feature folder (defined in [`05-architecture.md`](05-architecture.md)) at run time and converts them to kebab-case, so a module and its scope can never drift apart and nobody edits the config to add one. To those it adds the fixed scopes:

| Scope | For |
|---|---|
| `api` | API changes not inside one module (startup, `Common/`) |
| `web` | web changes not inside one module (shell, `lib/`) |
| `ui` | shared components and design tokens |
| `contract` | regenerated `contracts/openapi.json` and the generated client alone |
| `db` | entities' mapped shape and migrations |
| `demo` | provisioning and the demo story |
| `deploy` | Dockerfiles, Compose files, deployment |
| `deps` | dependency version changes |
| `tooling` | lint, format, hooks, scripts |
| `docs` | documentation outside the specification |
| `spec` | the specification under `docs/spec/` |
| `repo` | repository files (ignore files, licence, readme, agent files) |

### 4.4 `pnpm verify`

**TOOL-40.** `pnpm verify` runs `scripts/verify.mjs`, which executes the steps below in this order, stops at the first failure, prints each step's name and duration, and exits non-zero on failure. After step 4, the `API` lane and the `web` lane run in parallel. Inside the web lane, step 6a runs first, because it rewrites the generated client that 6b–6e read; 6b–6e then run in parallel.

| # | Step | Command (from the repository root) | Lane | Expected time (warm) | Catches |
|---|---|---|---|---|---|
| 1 | Lockfiles | `pnpm install --frozen-lockfile` and `dotnet restore --locked-mode` | serial | 2–4 s | a manifest changed without its lockfile, or a silent version drift |
| 2 | Format | `oxfmt --check .` and `dotnet csharpier check .` | serial | 2–3 s | unformatted files that bypassed the hook |
| 3 | Deny-list | `node scripts/deny-list.mjs --tree` | serial | under 1 s | private names in the working tree |
| 4 | API build | `dotnet build Tenure.slnx --no-restore` (warnings are errors; the build writes `contracts/openapi.json`) | serial | 10–25 s | compile errors, every analyzer and banned-API rule, vulnerable packages |
| 5a | API tests | `dotnet test --solution Tenure.slnx --no-build` (unit, structural and integration; see [`07-testing.md`](07-testing.md)) | API | 30–45 s | broken rules, isolation and authorization leaks, broken migrations |
| 5b | Pending model changes | `dotnet ef migrations has-pending-model-changes --no-build --project apps/api/src/Tenure.Api` | API | 3–5 s | an entity's mapped shape changed without a migration that matches it |
| 6a | Client and drift | `pnpm gen:api --client-only` (the API build is already current from step 4, so only Orval does work; step 5a's TEST-24 checks the golden file, which this step must not rewrite while 5a reads it), then `node scripts/drift.mjs`, which runs exactly the check of [`05-architecture.md`](05-architecture.md) API-74, `git diff --exit-code -- contracts/ apps/web/src/lib/api/generated/`, and also fails on untracked files in those paths (`git status --porcelain`) | web | 2–4 s | an API change committed without its regenerated contract or client |
| 6b | Type-check | `pnpm typecheck` | web | 3–5 s | type errors, including the web app against the regenerated client and typed routes |
| 6c | Lint | `pnpm lint` (Oxlint, whole web app, type-aware) | web | 2–3 s | every rule in section 2 |
| 6d | Web tests | `pnpm test:web` (Vitest, including the lint self-test, TOOL-41) | web | 5–10 s | broken helpers, schemas, components, and lint rules that stopped reporting |
| 6e | Dead code | `pnpm knip` | web | 3–5 s | unused files, exports and dependencies |

Budget for the whole command on a warm machine with the test database already running: **target 90 s, ceiling 180 s**. A cold first run (container start, first build, first restore) is not counted. If the total exceeds the ceiling, the suite is made faster (see [`07-testing.md`](07-testing.md)), never shortened by moving checks out.

`pnpm verify` does not run end-to-end tests, because they need the full Compose stack and a browser; `pnpm e2e` is run separately as 4.2 says.

**TOOL-41.** The lint self-test. `apps/web/tools/lint/fixtures/` holds one small file per custom or plugin rule (each forbidden right-to-left class with a variant, a cross-feature import by alias and by relative path, a shared component importing the generated client, `process.env` outside `lib/env.ts`, `"use server"`, a direct `fetch`, a bare disable comment) and one for each type-aware rule in TOOL-07. A Vitest test runs Oxlint with the real configuration on each fixture and asserts the exact rule id reported. It also runs on one clean fixture and asserts no report. This is what turns "the alpha plugin silently stopped loading" into a failing test.

## 5. Root scripts

**TOOL-42.** These are the only root commands an implementer needs. They are defined in the root `package.json` and implemented by small Node scripts in `scripts/` where more than one tool is involved; there is no task runner (one JavaScript package does not need one).

| Command | Does |
|---|---|
| `pnpm install` | installs JavaScript dependencies; `prepare` (`node scripts/prepare.mjs`) then installs the Git hooks and runs `dotnet tool restore` |
| `pnpm dev` | starts `compose.dev.yaml` (PostgreSQL, Mailpit), applies migrations to the development database, then runs the API with `dotnet watch` and `ConnectionStrings__Tenure` set to the development database (passwordless, [`05-architecture.md`](05-architecture.md) API-48) and the web app with `next dev` side by side with prefixed output |
| `pnpm build` | `dotnet build` of the solution and `next build` of the web app |
| `pnpm format` | Oxfmt and CSharpier over the whole repository, writing changes |
| `pnpm lint` | Oxlint over the web app with type-aware rules (.NET analyzers run as part of every `dotnet build`) |
| `pnpm lint:fix` | the same with `--fix` for the rules that can fix themselves |
| `pnpm typecheck` | `next typegen` then `tsc --noEmit` in `apps/web` |
| `pnpm test` | all API tests and all web tests; no end-to-end |
| `pnpm test:api -- <args>` | `dotnet test --project apps/api/tests/Tenure.Api.Tests` (which builds incrementally first) with Microsoft Testing Platform arguments passed through (for example `--filter-namespace`); see [`07-testing.md`](07-testing.md) |
| `pnpm test:web -- <args>` | Vitest with arguments passed through (for example `related --run <files>`) |
| `pnpm e2e` | Playwright against a running stack: the journeys of [`07-testing.md`](07-testing.md) section 8, in the pass that `TENURE_E2E_PASS` names |
| `pnpm check` | the fast inner loop for changed files only; defined in [`07-testing.md`](07-testing.md) |
| `pnpm gen:api` | builds the API (which writes `contracts/openapi.json`), runs Orval to regenerate the web client, then rewrites the permission golden file `apps/api/tests/Tenure.Api.Tests/Architecture/permissions.golden.txt` from the endpoint metadata by running its test in update mode ([`07-testing.md`](07-testing.md) TEST-24). With `--client-only` it skips the golden file. |
| `pnpm db:migrate` | applies migrations to the **development** database (`dotnet ef database update`). Deployed instances use the one-shot `migrate` service of [`08-self-hosting.md`](08-self-hosting.md) instead. |
| `pnpm db:reset` | drops and recreates the development database, then migrates. Refuses to run unless the connection string points at the local development database, so it cannot touch anything else. |
| `pnpm db:seed` | runs the API with its `seed` argument ([`05-architecture.md`](05-architecture.md) API-02; refused unless `ASPNETCORE_ENVIRONMENT=Development`), which provisions one demo organization in the development database through the same provisioning code as "Try demo" and prints how to enter as each of the three demo people ([`09-demo.md`](09-demo.md)) |
| `pnpm test:db:prune` | drops every `tenure_test_*` database on the test server except the one for the current schema ([`07-testing.md`](07-testing.md) TEST-12) |
| `pnpm verify` | the full gate, section 4.4 |
| `pnpm knip` | the unused-code check alone |
| `pnpm deny-list:history` | `node scripts/deny-list.mjs --history` plus `gitleaks git --redact` over the full history; run before the repository is made public and before each release tag |

**TOOL-43.** No root command creates or changes a migration. A schema change adds a migration with `dotnet ef migrations add <Name>` directly, in the same commit as the entity change ([`05-architecture.md`](05-architecture.md) API-32), so that a migration is always written on purpose and never as a side effect of another command.

## 6. AI-agent guardrail files

### 6.1 The files

**AGENT-01.** The repository carries exactly these agent files:

| File | Content |
|---|---|
| `AGENTS.md` (root) | the rulebook every agent and contributor reads first: commands, hard rules, where things go, recipes, definition of done |
| `apps/api/AGENTS.md` | rules for the API only |
| `apps/web/AGENTS.md` | rules for the web app only |
| `CLAUDE.md` at the root and in each app (`apps/api/CLAUDE.md`, `apps/web/CLAUDE.md`, as in the tree of [`05-architecture.md`](05-architecture.md)) | the single line `@AGENTS.md`, nothing else (6.2) |

**AGENT-02.** The files explain rules; the tools enforce them. Every hard rule in them names the mechanism that catches a violation, or says "review" when only a person catches it. A rule that a tool enforces is never weakened in the file to make a change pass.

**AGENT-03.** Versions are never written in these files (VER-03); they point at the manifests. Commands are copied verbatim from section 5 and change only when section 5 changes.

### 6.2 The one-line import file

**AGENT-05.** `CLAUDE.md` contains exactly one line, `@AGENTS.md`, at the root and beside each per-app `AGENTS.md`. Some agents load only the file named for them in the folder they work in; the import makes them read the same rules as every other agent without a second copy that could drift.

### 6.3 Rules the guardrail files rely on elsewhere

**AGENT-06.** Every enforcement the files name exists: the structural tests behind hard rules 1–4 and the lint rules behind the web rules. A new rule is added to a file in the same commit as the check that enforces it, so that no rule claims an enforcement that is not there.

**AGENT-07.** `CONTRIBUTING.md` repeats, for people, the commands, the commit convention and the hook rules, and points to `AGENTS.md` for the rest. It does not restate the hard rules, so there is one source.

## 7. Repository hygiene

**TOOL-44.** The repository started with a clean history (decision D1). `.gitignore`, `.gitattributes` and `.editorconfig` have existed since the first commit, so that no build output, editor state or secret enters it; `.dockerignore` sits beside them for the image builds.

**TOOL-45.** `.gitignore` (root) ignores at least: `node_modules/`, `.next/`, `out/`, `coverage/`, `playwright-report/`, `test-results/`, `*.tsbuildinfo`, `next-env.d.ts`; `**/bin/`, `**/obj/`, `*.user`, `.vs/`, `.idea/`, `.vscode/*` except `.vscode/extensions.json` and `.vscode/settings.json`, `.history/`; `.env`, `.env.*` except `.env.example`; `.denylist.local`; `*.pem`, `*.pfx`, `*.key`; `.data/` (the development file store, `./.data/files`, of [`08-self-hosting.md`](08-self-hosting.md)); OS files (`.DS_Store`, `Thumbs.db`).

**TOOL-46.** `.gitattributes`: `* text=auto eol=lf`, so every text file has LF endings on every platform (mixed endings make every diff noisy on Windows and break shell scripts in images). Binary types are marked `binary`: `*.png`, `*.jpg`, `*.webp`, `*.ico`, `*.woff2`, `*.xlsx`, `*.pdf`. `contracts/openapi.json` and `apps/web/src/lib/api/generated/**` are marked `linguist-generated=true -diff`, so reviews fold them away.

**TOOL-47.** `.editorconfig` (root): `root = true`; for all files `charset = utf-8`, `end_of_line = lf`, `insert_final_newline = true`, `trim_trailing_whitespace = true`, `indent_style = space`, `indent_size = 2`; for `*.cs`, `*.csproj`, `*.props`, `*.slnx` `indent_size = 4`, plus the analyzer severities of TOOL-28; for `*.md` `trim_trailing_whitespace = false`.

**TOOL-48.** `.dockerignore` (root) excludes `**/bin`, `**/obj`, `**/node_modules`, `**/.next`, `.git`, `.env*` (except `.env.example`), `.denylist.local`, `docs/`, `**/*.md` except what an image needs, test projects and fixtures. The `**/` prefix matters: a pattern like `*/bin` matches one directory level only and lets nested build output into the image context.

**TOOL-49.** Never committed, whatever the reason: secrets of any kind, `.env` files, the deny-list, build output, editor and IDE state, database dumps, uploaded files, screenshots or recordings of any other product, binaries larger than 1 MB (the pre-commit deny-list step rejects them; the expected binaries are the favicon, the fonts, the sample files and the landing page's images), and real personal data. Seeds, fixtures and docs use invented names and `example.com` or `example.org` addresses.

**TOOL-50.** Files a public repository needs:

| File | Content |
|---|---|
| `LICENSE` | MIT (decision D14), current year, the maintainer as copyright holder |
| `README.md` | outline: the wordmark over the demo's people; one sentence on what it is; live demo link; the launch film; features by area (everyone, managers, HR), each under a picture made from a real screen (`docs/media/`); quick start for self-hosting (link to `docs/self-hosting.md`); development quick start (`pnpm install`, `pnpm dev`); stack; repository layout in five lines; documentation map (`docs/spec/README.md`, `GLOSSARY.md`, `AGENTS.md`); licence |
| `CONTRIBUTING.md` | prerequisites (Node, pnpm, .NET SDK, a container engine or a PostgreSQL 18 server, gitleaks) with install hints but no versions; the commands of section 5; the commit convention; the rule that `pnpm verify` must pass; how to propose a change to the specification |
| `SECURITY.md` | how to report a vulnerability privately (GitHub private vulnerability reporting), what is in scope (the API, the web app, the Compose files; the hosted demo only by reporting, never by testing against other visitors' demos), and the expected response time |
| `.env.example` | every configuration variable with a comment and a placeholder, never a working value (variables are defined in [`08-self-hosting.md`](08-self-hosting.md)) |
| `.vscode/extensions.json`, `.vscode/settings.json` | recommended extensions (C#, Oxc) and "format on save" with the repository's formatters; optional for contributors |

No issue templates, code of conduct file, changelog generator or release automation at launch (goal G12); they can be added when there are contributors to need them.

**TOOL-51.** Before the repository is made public, and before each release tag, the maintainer runs `pnpm deny-list:history`; it must report nothing.

## Open points

None.
