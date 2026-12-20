# 08 — Self-hosting

This chapter covers how Tenure is packaged and run: the two container images, the single Compose file a self-hoster starts, every configuration variable, database migrations and the two database roles, first-run setup, file storage, email, health endpoints, logging, backup and restore, upgrades, and running behind a reverse proxy or a tunnel. Read it if you build the Dockerfiles, the Compose file, the API's start-up path, the setup feature, the storage or email services, or the operator documentation. The public demo is not special infrastructure: a hosted demo is an ordinary deployment of the same images with the demo switched on (`Tenure__Demo__Enabled=true`); the demo's behaviour is in [09-demo.md](09-demo.md).

Requirement prefixes: `HOST` for images, Compose and operations; `CFG` for configuration.

Related chapters: [04-security.md](04-security.md) owns sessions, cookies, password and token rules, rate limits on anonymous routes and upload content checks; [05-architecture.md](05-architecture.md) owns the folder tree, the API contract, the error-code catalogue and the frontend route table; [06-tooling.md](06-tooling.md) owns exact versions and image digests; [03-data-model.md](03-data-model.md) owns the tables named here.

## 1. Shape of an installation

One public origin. The browser talks only to the `web` container (Next.js). The web container serves pages and forwards every request under `/api/*` to the API container over the private Compose network. The API and the database have no published port. This gives first-party cookies, no cross-origin configuration, and one address to put behind a proxy.

```text
browser ──HTTP──▶ web :3000 ──/api/*──▶ api :8080 ──▶ postgres :5432
                                         │
                                         └──▶ files volume (/data/files)
migrate (one-shot, before api) ─────────────▶ postgres
```

| ID | Requirement |
|---|---|
| HOST-01 | The only service with a published port is `web`. `api` and `postgres` publish nothing. |
| HOST-02 | The web app forwards `/api/v1/*` to `${API_INTERNAL_URL}/api/v1/*` through one catch-all route handler, `src/app/api/v1/[...path]/route.ts`, which passes on the method, path, query, body, cookies and the whole response ([05-architecture.md](05-architecture.md) WEB-13, WEB-15). No other path is forwarded. The API's health paths (`/health/*`) are not under `/api/v1`, so they are unreachable from outside the private network |
| HOST-03 | The API never redirects HTTP to HTTPS and never calls HTTPS-redirection or HSTS middleware. TLS ends in front of the web container (a reverse proxy, a tunnel, or nothing on localhost); a redirect in the API behind a TLS-terminating proxy causes a redirect loop. |
| HOST-04 | Links the API builds (invitation, password reset) and the decision whether cookies are marked `Secure` come only from `Tenure__PublicUrl`, never from the request's `Host`, `X-Forwarded-Host` or `X-Forwarded-Proto` headers. A forged header therefore cannot change a link. |
| HOST-05 | A self-hosted instance holds exactly one real (non-demo) Organization, plus demo organizations when the demo is enabled. The only ways an Organization comes into existence are first-run setup (section 6) and demo provisioning ([09-demo.md](09-demo.md)). There is no other create-organization endpoint, no sign-up, and nothing seeded at start |

## 2. Container images

Both images are built from the repository root as the build context, because both apps read shared root files (`pnpm-workspace.yaml`, `pnpm-lock.yaml`, `Directory.Build.props`, `Directory.Packages.props`, `global.json`). A root `.dockerignore` excludes `.git`, every `node_modules`, `.next`, `bin`, `obj`, `TestResults`, `.env` and `.env.*` (except `.env.example`), and the `docs` folder.

Exact image tags and digests live in the version table of [06-tooling.md](06-tooling.md). The tags below are the ones verified on 2026-12-03 and are given so the reader knows which variant is meant.

### 2.1 API image (`apps/api/Dockerfile`)

| Stage | Base | What it does |
|---|---|---|
| `build` | .NET SDK 11 on Alpine (`mcr.microsoft.com/dotnet/sdk:11.0.101-alpine3.24`), pinned by tag and digest | Copies `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `nuget.config` (if present) and the API project file first, runs `dotnet restore`, then copies `apps/api/` and runs `dotnet publish -c Release -o /out --no-restore -p:UseAppHost=false`. The restore layer is cached on those files, so a code-only change does not download packages again. The solution is compiled once (publish only; no separate `dotnet build`). |
| `runtime` | ASP.NET Core runtime 11, Alpine "extra" variant (`mcr.microsoft.com/dotnet/aspnet:11.0.1-alpine3.24-extra`), pinned by tag and digest | The `-extra` variant already carries ICU and time-zone data, so nothing is installed. Copies `/out` to `/app`; creates `/data/files` owned by the image's non-root user; runs as that user. |

| ID | Requirement |
|---|---|
| HOST-10 | The runtime stage sets `ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false`, `ENV ASPNETCORE_HTTP_PORTS=8080`, `EXPOSE 8080`, and `USER $APP_UID` (the non-root `app` user that the official .NET images define, UID 1654). The process never runs as root. |
| HOST-11 | The runtime image contains time-zone data and ICU, because every Organization has an IANA time zone and dates are computed in it. The `-extra` runtime variant provides both; the plain Alpine runtime does not, and without them time-zone conversion fails at run time, not at build time |
| HOST-12 | At start, before it listens, the API resolves the time zones `America/New_York`, `Asia/Kolkata` and `Pacific/Auckland` and the culture `en-US`. If any lookup fails it logs one error naming the missing time-zone data or ICU and exits with code 1. This makes a broken image fail on its first start instead of on the first date calculation. |
| HOST-13 | The image creates `/data/files` with `mkdir -p` and `chown $APP_UID` before `USER`. Docker copies a directory's ownership into a new named volume mounted on it, so the non-root API can write to the `files` volume without any manual `chown`. |
| HOST-14 | The final image contains only the published API, its built-in sample files (section 7.1), ICU and time-zone data. It contains no SDK, no source code, no test projects, no `appsettings.Development.json`, no `.env` file and no secret. |
| HOST-15 | One image serves every purpose, chosen by the argument passed to the entry point: no argument starts the web server; `migrate` applies pending migrations and exits (section 5); `reset-link --email <address>` prints a one-time password-reset link and exits (section 6.4); `seed` is a development-only argument refused unless `ASPNETCORE_ENVIRONMENT=Development` ([05-architecture.md](05-architecture.md) API-02). `reset-link` is the only production console command besides `migrate`. The entry point is `ENTRYPOINT ["dotnet", "<entry assembly>.dll"]`, where the assembly name is the one [05-architecture.md](05-architecture.md) fixes. There is no second image for migrations |
| HOST-16 | The image works with a read-only root file system and a writable `/tmp` only (plus the `files` volume). Nothing at run time writes inside `/app`. |
| HOST-17 | The image defines no `HEALTHCHECK`; health checks live in the Compose files (section 4), so they are written once per deployment. The image's own `wget` (BusyBox, part of Alpine) is what those checks call, so the API needs no probe mode of its own. |

### 2.2 Web image (`apps/web/Dockerfile`)

| Stage | Base | What it does |
|---|---|---|
| `deps` | Node.js on Alpine (`node:26.14.0-alpine3.24`), pinned by tag and digest | Installs the pnpm version named in the root `package.json` `packageManager` field with `npm install -g pnpm@<that version>` (Corepack is no longer bundled with Node.js 25 and later). Copies the workspace manifests and the lockfile, then runs `pnpm install --frozen-lockfile --filter <web package>...`. |
| `build` | same | Copies `apps/web`, which includes the committed generated client in `src/lib/api/generated/` ([05-architecture.md](05-architecture.md)). Runs `next build` with `NEXT_TELEMETRY_DISABLED=1` and `output: "standalone"`. |
| `runtime` | same Node.js Alpine image | Copies `.next/standalone`, then `.next/static` into `apps/web/.next/static` and `public` into `apps/web/public` inside it. Sets `NODE_ENV=production`, `HOSTNAME=0.0.0.0`, `PORT=3000`, `NEXT_TELEMETRY_DISABLED=1`. Runs as the image's `node` user. Command: `node apps/web/server.js`. |

| ID | Requirement |
|---|---|
| HOST-20 | `next.config.ts` sets `output: "standalone"` and `outputFileTracingRoot` to the repository root. In a pnpm workspace the standalone folder mirrors the repository layout, which is why the server lives at `apps/web/server.js` inside the image's `/app`. |
| HOST-21 | The web image's `ENV HOSTNAME=0.0.0.0` is required: Docker otherwise sets `HOSTNAME` to the container id, the Next.js standalone server binds to that address only, and a health check on `127.0.0.1` fails. |
| HOST-22 | The web app uses no `NEXT_PUBLIC_*` variable. The browser needs no API address (one origin), so one built image runs at any public address. |
| HOST-23 | `API_INTERNAL_URL` is set on the `web` service at run time (`http://api:8080`) and read at request time by the server side of the web app, both for the `/api/v1/*` route handler and for server-side session reads ([05-architecture.md](05-architecture.md) WEB-14, WEB-15). `next.config.ts` reads no environment variable. It is not a build argument, so one built image works with any API address. Every Compose file in this repository names the API service `api` and lets it listen on 8080 |
| HOST-24 | The web container works with a read-only root file system plus writable `/tmp` and `/app/apps/web/.next/cache` (both tmpfs). |
| HOST-25 | The web app serves `GET /health` as a static route handler that returns `200` with the body `ok` and calls nothing. It is not under `/api`, so it is answered by the web container itself and not forwarded. |
| HOST-26 | The final web image contains the standalone server, static assets and `public` only: no source maps uploaded anywhere, no development dependencies, no `.env` file. |

## 3. Configuration

### 3.1 Rules

| ID | Requirement |
|---|---|
| CFG-01 | All configuration comes from environment variables. The API binds them to typed options classes with validation that runs at start (`ValidateOnStart`). A missing required value or a malformed value stops the process with exit code 1 and one log line naming the key and the reason (for example `Tenure:PublicUrl must be an absolute http or https URL`). The value itself is never logged. |
| CFG-02 | API variable names follow the .NET convention `Section__Key`; every Tenure-specific option lives under the `Tenure` section. Flat names such as `DATABASE_URL` are not used. |
| CFG-03 | An empty string is treated exactly like an unset variable. Compose passes optional values as `${NAME:-}`, so without this rule an empty value would fail validation or switch a feature on. |
| CFG-04 | Configuration values, connection strings, passwords, tokens, cookies, `Authorization` headers and request bodies are never written to a log. The one deliberate exception is the generated setup code (HOST-52). An analyzer rule bans direct console writes, so logging goes through the logger only (see [06-tooling.md](06-tooling.md)). |
| CFG-05 | `.env.example` at the repository root lists every variable a self-hoster can set in `.env`, grouped as in the table below, with a one-line comment each and placeholder values that cannot work (for example `POSTGRES_PASSWORD=change-me-run-openssl-rand-hex-24`). It contains the command to generate a password: `openssl rand -hex 24`. |
| CFG-06 | Database passwords contain only letters and digits. They are inserted into connection strings by Compose, where a `;` or `=` would break the string; the generated hex values above satisfy this. The setup guide says so next to each password. |
| CFG-07 | Demo-related options are off by default: `Tenure__Demo__Enabled=false`, `Tenure__ApiReference__Enabled=false`. When `Tenure__Demo__Enabled` is `false`, every other `Tenure__Demo__*` value is ignored and not validated. |
| CFG-08 | The `Secure` flag on every cookie the API sets is on when `Tenure__PublicUrl` starts with `https://` and off when it starts with `http://`. A self-hoster who opens Tenure over plain HTTP on a LAN address would otherwise see sign-in silently fail, because browsers drop `Secure` cookies on HTTP. Cookie attributes otherwise follow [04-security.md](04-security.md). |
| CFG-09 | Which restrictions apply to an Organization is decided by that Organization's own demo flag ([03-data-model.md](03-data-model.md)), never by `Tenure__Demo__Enabled` and never by anything the client sends. The instance switch only decides whether the landing page, `/demo` and the demo endpoints exist. |
| CFG-10 | No credentials for any user appear in configuration. There is no variable that creates an administrator. |

### 3.2 Every variable

"Used by" names the Compose service or process that reads the value. "`.env` key" is the name a self-hoster sets in `.env`; Compose passes it into the container under the name in the first column. Variables marked "image" are set in the Dockerfile and normally left alone.

| Name in the container | `.env` key | Used by | Required | Default | Purpose | Example |
|---|---|---|---|---|---|---|
| `POSTGRES_PASSWORD` | same | `postgres` | yes | none (Compose refuses to start) | Password of the database superuser `postgres`. Used only by the database container and its first-start script. | `9f2c…` (48 hex characters) |
| `TENURE_DB_MIGRATOR_PASSWORD` | same | `postgres` (first-start script), `migrate` (inside the connection string) | yes | none (Compose refuses to start) | Password of `tenure_migrator`, the role that owns the schema. | 48 hex characters |
| `TENURE_DB_APP_PASSWORD` | same | `postgres` (first-start script), `api` (inside the connection string) | yes | none (Compose refuses to start) | Password of `tenure_app`, the data-only role. | 48 hex characters |
| `ConnectionStrings__Tenure` | (built by Compose) | `migrate`, `api` | yes | built from the two passwords above; `migrate` gets the migrator role, `api` the app role | Npgsql connection string. | `Host=postgres;Port=5432;Database=tenure;Username=tenure_app;Password=…` |
| (host port binding) | `TENURE_PORT` | Compose (`web`) | no | `3000` | Host port that reaches the web container. | `8080` |
| (host address binding) | `TENURE_BIND_ADDRESS` | Compose (`web`) | no | `127.0.0.1` | Host interface the port is published on. Loopback by default so a fresh install is not exposed on the network; set `0.0.0.0` to reach it from other machines without a proxy. | `0.0.0.0` |
| `Tenure__PublicUrl` | `TENURE_PUBLIC_URL` | `api` | yes (Compose supplies the default) | `http://localhost:3000` | The address people type, without a path. Base of every link the API builds; decides the cookie `Secure` flag (CFG-08). | `https://hr.example.com` |
| `Tenure__Setup__Code` | `TENURE_SETUP_CODE` | `api` | no | unset: a code is generated and logged once (section 6) | One-time code that guards first-run setup. If set, at least 16 characters. | `a long random string` |
| `Tenure__Storage__Path` | (fixed in Compose) | `api` | no | `/data/files` in the image; development default `./.data/files` (in `appsettings.Development.json`) | Directory where uploaded files are stored; the `files` volume is mounted there. | `/data/files` |
| `Tenure__Email__Host` | `TENURE_SMTP_HOST` | `api` | no | unset: no email is sent; links are shown to copy (section 8) | SMTP server host name. Setting it turns email on. | `smtp.example.com` |
| `Tenure__Email__Port` | `TENURE_SMTP_PORT` | `api` | no | `587` | SMTP port. | `465` |
| `Tenure__Email__Security` | `TENURE_SMTP_SECURITY` | `api` | no | `StartTls` | `StartTls`, `SslOnConnect` or `None` (`None` only for a local mail catcher). | `SslOnConnect` |
| `Tenure__Email__Username` | `TENURE_SMTP_USERNAME` | `api` | no | unset: no authentication | SMTP user. | `tenure@example.com` |
| `Tenure__Email__Password` | `TENURE_SMTP_PASSWORD` | `api` | only if a username is set | none | SMTP password. | — |
| `Tenure__Email__From` | `TENURE_SMTP_FROM` | `api` | only if `Host` is set | none | Sender, as `Name <address>` or a bare address. | `Tenure <hr@example.com>` |
| `Tenure__Demo__Enabled` | `TENURE_DEMO_ENABLED` | `api` | no | `false` | Turns on the landing page, `/demo` and the demo endpoints, and turns first-run setup off (section 6). | `true` |
| `Tenure__Demo__LifetimeHours` | `TENURE_DEMO_LIFETIME_HOURS` | `api` | no | `4` | Lifetime of a demo organization, 1 to 24. | `4` |
| `Tenure__Demo__MaxLiveOrganizations` | `TENURE_DEMO_MAX_LIVE` | `api` | no | `200` | Global cap on live demo organizations, 1 to 2000. | `200` |
| `Tenure__Demo__StartsPerAddressPerHour` | `TENURE_DEMO_STARTS_PER_HOUR` | `api` | no | `3` | New demos one visitor address may start in a rolling hour, 1 to 100. | `3` |
| `Tenure__Demo__ConcurrentProvisionings` | `TENURE_DEMO_CONCURRENT` | `api` | no | `2` | Provisionings that may run at once, 1 to 8. | `2` |
| `Tenure__Demo__WritesPerMinute` | `TENURE_DEMO_WRITES_PER_MINUTE` | `api` | no | `120` | Writes one demo session may make in a minute ([09-demo.md](09-demo.md) DEMO-53), 1 to 10000, or `0` for no limit (the test host uses `0` for the isolation sweep). | `120` |
| `DEMO_VISITS_URL` | `TENURE_DEMO_VISITS_URL` | `web` | no | unset: nothing is counted | Address of the operator's own Umami, which then counts visits to the public demo pages and to no other page ([09-demo.md](09-demo.md) DEMO-73). A malformed value, or one of the pair without the other, stops the web container at start. | `https://stats.example.com` |
| `DEMO_VISITS_WEBSITE_ID` | `TENURE_DEMO_VISITS_WEBSITE_ID` | `web` | only if the address is set | none | The website's id in that Umami. | a UUID |
| `Tenure__ApiReference__Enabled` | `TENURE_API_REFERENCE_ENABLED` | `api` | no | `false` | Serves the interactive API reference ([05-architecture.md](05-architecture.md) fixes its path). | `true` |
| `Tenure__Http__ClientIpHeader` | `TENURE_CLIENT_IP_HEADER` | `api` | no | unset: use the address that connected to the API (the web container's), so all visitors share one partition (HOST-96) | Name of a header, set by a proxy in front, that carries the visitor's address. Only name a header your proxy always overwrites. | `X-Real-IP`, `CF-Connecting-IP` |
| `Logging__LogLevel__Default` | `TENURE_LOG_LEVEL` | `api` | no | `Information` | Standard .NET minimum log level. | `Warning` |
| `ASPNETCORE_HTTP_PORTS` | (image) | `api` | no | `8080` | Port the API listens on inside the container. Changing it breaks HOST-23. | `8080` |
| `API_INTERNAL_URL` | (fixed in Compose) | `web` | no | `http://api:8080` | Address of the API on the private network, read at request time for the `/api/v1/*` route handler and server-side calls (HOST-23). | `http://api:8080` |
| `HOSTNAME` | (image) | `web` | no | `0.0.0.0` | Listen address of the Next.js server (HOST-21). | `0.0.0.0` |
| `PORT` | (image) | `web` | no | `3000` | Listen port of the Next.js server. | `3000` |
| `NEXT_TELEMETRY_DISABLED` | (image) | `web` build and run | no | `1` | Turns off the framework's anonymous telemetry. | `1` |

Not configuration on purpose: the upload size limit and allowed types (fixed in section 7), the demo's per-organization limits (fixed in [09-demo.md](09-demo.md)), the session key ring (stored in the database, HOST-46), and any authentication signing key (sessions are cookie-based; see [04-security.md](04-security.md)).

## 4. The Compose file

One file at the repository root, `compose.yaml`. A self-hoster runs: clone, `cp .env.example .env`, fill in the three passwords, `docker compose up -d`. The file below is normative; implementers may reformat it but not change its behaviour. Image tags are written as `<pinned>`; the exact values come from [06-tooling.md](06-tooling.md).

```yaml
name: tenure

x-service: &service
  restart: unless-stopped
  security_opt: ["no-new-privileges:true"]
  logging:
    driver: json-file
    options: { max-size: "10m", max-file: "3" }

x-api-build: &api-build
  context: .
  dockerfile: apps/api/Dockerfile

services:
  postgres:
    <<: *service
    image: postgres:<pinned 18.x alpine>
    environment:
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:?Set POSTGRES_PASSWORD in .env}
      TENURE_DB_MIGRATOR_PASSWORD: ${TENURE_DB_MIGRATOR_PASSWORD:?Set TENURE_DB_MIGRATOR_PASSWORD in .env}
      TENURE_DB_APP_PASSWORD: ${TENURE_DB_APP_PASSWORD:?Set TENURE_DB_APP_PASSWORD in .env}
    volumes:
      - pgdata:/var/lib/postgresql
      - ./deploy/postgres/init:/docker-entrypoint-initdb.d:ro
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "postgres", "-d", "tenure"]
      interval: 5s
      timeout: 3s
      retries: 30
      start_period: 30s

  migrate:
    <<: *service
    restart: "no"
    build: *api-build
    image: tenure-api:local
    command: ["migrate"]
    environment:
      ConnectionStrings__Tenure: Host=postgres;Port=5432;Database=tenure;Username=tenure_migrator;Password=${TENURE_DB_MIGRATOR_PASSWORD:?}
    depends_on:
      postgres: { condition: service_healthy }
    read_only: true
    tmpfs: [/tmp]
    cap_drop: [ALL]

  api:
    <<: *service
    build: *api-build
    image: tenure-api:local
    environment:
      ConnectionStrings__Tenure: Host=postgres;Port=5432;Database=tenure;Username=tenure_app;Password=${TENURE_DB_APP_PASSWORD:?}
      Tenure__PublicUrl: ${TENURE_PUBLIC_URL:-http://localhost:3000}
      Tenure__Setup__Code: ${TENURE_SETUP_CODE:-}
      Tenure__Storage__Path: /data/files
      Tenure__Email__Host: ${TENURE_SMTP_HOST:-}
      Tenure__Email__Port: ${TENURE_SMTP_PORT:-}
      Tenure__Email__Security: ${TENURE_SMTP_SECURITY:-}
      Tenure__Email__Username: ${TENURE_SMTP_USERNAME:-}
      Tenure__Email__Password: ${TENURE_SMTP_PASSWORD:-}
      Tenure__Email__From: ${TENURE_SMTP_FROM:-}
      Tenure__Demo__Enabled: ${TENURE_DEMO_ENABLED:-false}
      Tenure__Demo__LifetimeHours: ${TENURE_DEMO_LIFETIME_HOURS:-}
      Tenure__Demo__MaxLiveOrganizations: ${TENURE_DEMO_MAX_LIVE:-}
      Tenure__Demo__StartsPerAddressPerHour: ${TENURE_DEMO_STARTS_PER_HOUR:-}
      Tenure__Demo__ConcurrentProvisionings: ${TENURE_DEMO_CONCURRENT:-}
      Tenure__Demo__WritesPerMinute: ${TENURE_DEMO_WRITES_PER_MINUTE:-}
      Tenure__ApiReference__Enabled: ${TENURE_API_REFERENCE_ENABLED:-false}
      Tenure__Http__ClientIpHeader: ${TENURE_CLIENT_IP_HEADER:-}
      Logging__LogLevel__Default: ${TENURE_LOG_LEVEL:-Information}
    volumes:
      - files:/data/files
    depends_on:
      migrate: { condition: service_completed_successfully }
    read_only: true
    tmpfs: [/tmp]
    cap_drop: [ALL]
    healthcheck:
      test: ["CMD", "wget", "-q", "--spider", "http://127.0.0.1:8080/health/ready"]
      interval: 10s
      timeout: 3s
      retries: 6
      start_period: 20s

  web:
    <<: *service
    build:
      context: .
      dockerfile: apps/web/Dockerfile
    image: tenure-web:local
    environment:
      API_INTERNAL_URL: http://api:8080
      DEMO_VISITS_URL: ${TENURE_DEMO_VISITS_URL:-}
      DEMO_VISITS_WEBSITE_ID: ${TENURE_DEMO_VISITS_WEBSITE_ID:-}
    ports:
      - "${TENURE_BIND_ADDRESS:-127.0.0.1}:${TENURE_PORT:-3000}:3000"
    depends_on:
      api: { condition: service_healthy }
    read_only: true
    tmpfs: [/tmp, /app/apps/web/.next/cache]
    cap_drop: [ALL]
    healthcheck:
      test: ["CMD", "wget", "-q", "--spider", "http://127.0.0.1:3000/health"]
      interval: 10s
      timeout: 3s
      retries: 6
      start_period: 15s

  mailpit:
    profiles: [mail]
    <<: *service
    image: axllent/mailpit:<pinned>
    ports:
      - "127.0.0.1:8025:8025"

volumes:
  pgdata:
  files:
```

| ID | Requirement |
|---|---|
| HOST-30 | `compose.yaml` sits at the repository root and contains exactly the services `postgres`, `migrate`, `api`, `web`, and `mailpit` behind the `mail` profile. It contains no object store, no reverse proxy and no CPU, memory or PID caps (a self-hoster's hardware is unknown; section 12 shows how to add caps). |
| HOST-31 | The bundled database is PostgreSQL 18, the version used everywhere (development, tests, the hosted demo). The application uses no feature that exists only in a later major. The volume is mounted at `/var/lib/postgresql`, the layout PostgreSQL 18 images expect. |
| HOST-32 | The three passwords use the `${VAR:?message}` form, so `docker compose up` refuses to start until they are set. There is no default password anywhere. |
| HOST-33 | Every service has `restart: unless-stopped` (except `migrate`, which is `"no"`), `no-new-privileges:true`, and a `json-file` log limit of 10 MB × 3 files, so logs cannot fill the disk. `migrate`, `api` and `web` also drop all Linux capabilities and run with a read-only root file system. |
| HOST-34 | The `postgres` health check connects over TCP (`-h 127.0.0.1`) to the `tenure` database. The official image runs its first-start scripts on a socket-only temporary server; a socket check could report healthy before the roles exist, and `migrate` would then fail. |
| HOST-35 | `migrate` and `api` both declare the same `build` and `image`, so Compose builds the API image once and never tries to pull `tenure-api:local` from a registry. |
| HOST-36 | Mailpit is optional and only for someone working on email templates. With the `mail` profile active, set `TENURE_SMTP_HOST=mailpit`, `TENURE_SMTP_PORT=1025`, `TENURE_SMTP_SECURITY=None`, `TENURE_SMTP_FROM=tenure@localhost`; its interface is on `http://127.0.0.1:8025`. |

### 4.1 What the first `docker compose up -d` does

1. Compose builds `tenure-api:local` and `tenure-web:local` from the clone.
2. `postgres` starts on an empty volume, creates the cluster, and runs `deploy/postgres/init/` once (section 5.2): it creates the `tenure` database and the roles `tenure_migrator` and `tenure_app`. It then restarts on TCP and becomes healthy.
3. `migrate` connects as `tenure_migrator`, applies every migration (on a new database: the single initial migration), logs the names of the migrations it applied, and exits 0.
4. `api` starts as `tenure_app`: validates its options (CFG-01), checks time-zone data and ICU (HOST-12) and the storage path (HOST-65), confirms the schema has no pending migration (HOST-43), finds no Organization, and writes the setup code to its log once (section 6). It becomes healthy when `/health/ready` reaches the database.
5. `web` starts and becomes healthy.
6. Opening `http://localhost:3000` shows `/setup`. `docker compose logs api` shows the setup code.

| ID | Requirement |
|---|---|
| HOST-37 | A fresh clone on a clean machine, with only the three passwords set, reaches step 6 with no other action. This exact sequence is run by hand before every release, because there is no CI to catch a broken Compose file (see [07-testing.md](07-testing.md)). |
| HOST-38 | If `migrate` fails, `api` and `web` do not start (`service_completed_successfully`). `docker compose ps -a` shows `migrate` exited non-zero and `docker compose logs migrate` names the failing migration. |

## 5. Database roles and migrations

### 5.1 Why two roles

The schema is changed only by a one-shot `migrate` service connecting as `tenure_migrator`, which owns the database. The running API connects as `tenure_app`, which can read and write rows and nothing else. A compromised or buggy API therefore cannot drop or alter tables, and the same arrangement works on a shared database server where the application role is never given schema rights.

| Role | Used by | Rights |
|---|---|---|
| `postgres` | the database container only (first start, backups, restores, manual maintenance) | superuser |
| `tenure_migrator` | `migrate` | owns database `tenure` and its `public` schema; DDL |
| `tenure_app` | `api` | `CONNECT` on `tenure`; `USAGE` on schema `public`; `SELECT, INSERT, UPDATE, DELETE` on every table except `audit_events`, where it has only `SELECT, INSERT` (HOST-47), and `USAGE, SELECT` on every sequence the migrator creates (through default privileges). No DDL, no `TEMPORARY`, no `TRUNCATE`, cannot create databases or roles. |

### 5.2 First-start script

`deploy/postgres/init/10-tenure.sh` runs once, when the volume is empty. It must stop on the first error (`set -eu`, `psql -v ON_ERROR_STOP=1`) and pass passwords to `psql` as variables, never on a command line that `ps` can show. Its SQL is:

```sql
CREATE ROLE tenure_migrator LOGIN PASSWORD :'migrator_password';
CREATE ROLE tenure_app LOGIN PASSWORD :'app_password';
ALTER ROLE tenure_app SET statement_timeout = '30s';
CREATE DATABASE tenure OWNER tenure_migrator;
REVOKE ALL ON DATABASE tenure FROM PUBLIC;
GRANT CONNECT ON DATABASE tenure TO tenure_app;
\connect tenure
GRANT USAGE ON SCHEMA public TO tenure_app;
ALTER DEFAULT PRIVILEGES FOR ROLE tenure_migrator IN SCHEMA public
  GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO tenure_app;
ALTER DEFAULT PRIVILEGES FOR ROLE tenure_migrator IN SCHEMA public
  GRANT USAGE, SELECT ON SEQUENCES TO tenure_app;
```

| ID | Requirement |
|---|---|
| HOST-40 | The roles and grants above are the complete set. The guide states that changing a database password later means `ALTER ROLE … PASSWORD` inside the container (the first-start script never runs again) followed by updating `.env` and `docker compose up -d`. |
| HOST-41 | The `migrate` command applies all pending EF Core migrations with the migrator connection, logs each applied migration's name, and exits 0. On any error it logs the error and exits 1. It never seeds data. A run with nothing pending logs `No pending migrations` and exits 0. |
| HOST-42 | The API never changes the schema: it does not call `Migrate()`, `EnsureCreated()` or any DDL, and there is no "migrate on start" option. With one `migrate` job per start there is nothing to race, so no advisory lock and no migration bundle are used. |
| HOST-43 | At start the API reads the applied-migration history and compares it with the migrations compiled into it. If any is pending it logs `Database schema is behind this version of Tenure; run the migrate service` and exits 1. This stops an API from serving on a stale schema. |
| HOST-44 | Data deletion in the application (including demo cleanup) uses `DELETE`, never `TRUNCATE`; the app role has no `TRUNCATE` right. |
| HOST-45 | Migrations shipped in a release must apply safely to a database that holds real data, and are forward-only. A change that would lose data (dropping a column with content, renaming a column, narrowing a type) is done in two releases: release N adds the new shape and writes both the old and the new; release N+1 removes the old shape. A single release never drops something the previous release still reads |
| HOST-46 | The data-protection key ring that protects session cookies is stored in a table in `tenure` (see [04-security.md](04-security.md)), so a redeploy does not sign everyone out, the root file system can stay read-only, and a database backup covers it. |
| HOST-47 | The audit trail is append-only for the application ([03-data-model.md](03-data-model.md) DM-103). After applying migrations, every run of the `migrate` command executes `DO $$ BEGIN IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'tenure_app') THEN REVOKE UPDATE, DELETE ON audit_events FROM tenure_app; END IF; END $$;` (idempotent, so it also covers a table re-created by a migration; it does nothing on a development or test database without that role). The statement lives in `Common/Persistence/MigrateCommand.cs`, the one hand-written SQL file besides `RowLocks.cs` ([05-architecture.md](05-architecture.md) API-34, [04-security.md](04-security.md) ISO-11). A deployment test asserts that `tenure_app` cannot update or delete a row of `audit_events`. |

## 6. First-run setup

A new self-hosted instance has no Organization and no users. The first Admin creates both in the browser on `/setup`. The page exists only while setup is possible and is guarded by a one-time code, so an instance reachable from the internet before setup cannot be claimed by whoever opens it first.

### 6.1 When setup is available

Setup is open only when the demo is disabled and no non-demo organization exists: `Tenure__Demo__Enabled` is `false`, and no Organization without the demo flag exists ([04-security.md](04-security.md) SEC-31). A demo host therefore never offers setup, and a self-hoster who wants demo organizations on a real instance completes setup first and then enables the demo.

| ID | Requirement |
|---|---|
| HOST-50 | `GET /api/v1/instance` is anonymous and returns `{ "setupRequired": bool, "demoEnabled": bool, "demoLifetimeHours": int }`. The web app uses it (on the server, not cached across requests while `setupRequired` is true) to decide what `/` shows. It reveals nothing else. |
| HOST-51 | While setup is available: `/`, `/sign-in` and every page of the signed-in application redirect to `/setup`. When setup is not available: `/setup` returns the framework's not-found page and every `/api/v1/setup/*` endpoint returns `404`. |
| HOST-52 | The setup code is `Tenure__Setup__Code` when that is set. Otherwise, when setup is available at start, the API generates a code from a cryptographic random source in the format of [04-security.md](04-security.md) SEC-32: 20 characters of Crockford base32 (`0123456789ABCDEFGHJKMNPQRSTVWXYZ`, 100 bits), shown in five groups of four separated by hyphens. It is held in memory only and written to the log once, at `Warning` level, as: `First-run setup: open <PublicUrl>/setup and enter the code XXXX-XXXX-XXXX-XXXX-XXXX`. A restart before setup generates and logs a new code; the old one stops working |
| HOST-53 | The API compares codes in constant time, ignoring hyphens and letter case. Both setup endpoints are rate limited per client address as anonymous routes ([04-security.md](04-security.md)); a wrong code returns `403` with error code `setup.invalid_code` (catalogue in [05-architecture.md](05-architecture.md)) |
| HOST-54 | When setup is complete and `Tenure__Setup__Code` is still set, the API logs once at start, at `Warning`: `Tenure__Setup__Code is set but setup is complete; remove it from the environment`. |

### 6.2 The setup page

Two steps on one page, `/setup`, with no sign-in form and the text wordmark only.

1. **Code.** One field, "Setup code", with the help text "Find it in the API log: `docker compose logs api`". Submitting calls `POST /api/v1/setup/code-check` with `{ code }` (`204` if correct, `403` otherwise). On success the page shows step 2 and keeps the code in memory for the final call.
2. **Organization and first Admin.** The form below. Submitting calls `POST /api/v1/setup` with the code and every field.

| Field | Rule | Default |
|---|---|---|
| Organization name | required, 2 to 100 characters after trimming | empty |
| Time zone | required; an IANA zone id that the server can resolve | the browser's zone (`Intl.DateTimeFormat().resolvedOptions().timeZone`) |
| Currency | required; an active ISO 4217 code from the server's list | `USD` |
| First company (legal name) | required, 2 to 150 characters | the organization name |
| Your full name | required, 1 to 100 characters | empty |
| Your work email | required, valid address, at most 254 characters | empty |
| Password, confirm password | required; the password rules of [04-security.md](04-security.md); both equal | empty |

The page states under the time-zone and currency fields that both are fixed for the Organization (one time zone and one currency per Organization).

### 6.3 What setup creates

| ID | Requirement |
|---|---|
| HOST-55 | `POST /api/v1/setup` runs in one database transaction that first takes a transaction-level advisory lock (`pg_advisory_xact_lock` with a fixed key) and then re-checks that setup is available. A second, concurrent submission therefore gets `404` after the first commits, and never a second Organization. |
| HOST-56 | The transaction creates what [05-architecture.md](05-architecture.md) lists for the organization factory's minimal profile (`IOrganizationFactory.CreateAsync(Minimal)`): the Organization (name, time zone, currency, demo flag off); its first company with the given legal name; the default shift "Standard" (Monday to Friday, 09:00 to 17:00, shortfall allowance 0, as [02-rules/shifts-and-holidays.md](02-rules/shifts-and-holidays.md) defines it); the first person as an Employee record (status Active, joining date = today in the Organization's time zone, the new company, no department, the default shift from the joining date, an employee number from the Organization's counter) with an Admin account, the given email and password, and the compensation permission; a pay structure with the defaults (basic salary 0.00, bank transfer); and one audit entry "Organization created through first-run setup". Nothing else is seeded: no departments, leave policies, holidays or sample people |
| HOST-57 | On success the API discards the in-memory code, signs the new Admin in (the normal session cookie, see [04-security.md](04-security.md)), and returns `201`. The web app then opens `/admin/dashboard`. From that moment HOST-51's "not available" behaviour applies |
| HOST-58 | Validation errors return `400` with field errors in the standard error shape ([05-architecture.md](05-architecture.md)) and create nothing. |

### 6.4 Recovering a locked-out Admin

If every Admin has lost access and no email is configured, an operator with access to the server runs:

```bash
docker compose run --rm api reset-link --email admin@example.com
```

| ID | Requirement |
|---|---|
| HOST-59 | The `reset-link` command issues an ordinary password-reset token for the active user with that email (the same token, lifetime and single use as the reset flow in [04-security.md](04-security.md)), prints the link built from `Tenure__PublicUrl` to standard output, writes an audit entry "Password reset link issued from the server console", and exits 0. It exits 2 with a message if no active user has that email, and refuses (exit 2) users of a demo organization. It never prints or changes a password. It is the only production console command besides `migrate` (HOST-15). |

## 7. File storage

Uploaded files (employee documents, expense receipts, profile pictures, organization documents, asset attachments) are stored on the server's disk under one directory, which in Compose is the `files` named volume. Files are never stored in the database and are never served from a public URL.

| ID | Requirement |
|---|---|
| HOST-60 | All file access goes through one interface in the API with four operations: save a stream under a new key and return the key; open a key for reading; delete a key; delete every key of an Organization. The only implementation at launch writes to `Tenure__Storage__Path`. No S3 or other remote adapter ships; adding one later must not change any caller. |
| HOST-61 | A stored file's key is `org/<organizationId>/<uuid>`, where the uuid is generated by the server. The client's file name is never part of a path; it is kept as metadata in the stored-file table ([03-data-model.md](03-data-model.md)) with the content type, size and the Organization. |
| HOST-62 | Upload and download are API endpoints behind the session and the Organization filter. A download checks that the stored-file row belongs to the caller's Organization and that the caller may see the record it is attached to, then streams the file with `Content-Disposition: attachment` (or `inline` for images shown in the page) and `X-Content-Type-Options: nosniff`. |
| HOST-63 | Allowed content: JPEG, PNG, WebP and PDF, recognised by the file's leading bytes, not by its extension or the client's content type. Maximum size 5 MB per file. A larger body returns `413` with `common.payload_too_large` (raised by the request-size limit before any handler runs); any other content returns `422` with `common.file_type_not_allowed` (catalogue in [05-architecture.md](05-architecture.md)). The full input rules are in [04-security.md](04-security.md) |
| HOST-64 | Deleting a record that owns a file deletes the stored-file row and the file in the same request; if the file deletion fails, the error is logged and the request still succeeds (an orphan file is harmless, a dangling row is not). |
| HOST-65 | At start the API checks that `Tenure__Storage__Path` exists and is writable by creating and deleting a probe file. If not, it logs the path and exits 1. |

### 7.1 Built-in sample files

Users of a demo organization never upload; wherever a file is needed they choose from built-in sample files ([09-demo.md](09-demo.md)). These files ship inside the API image.

| ID | Requirement |
|---|---|
| HOST-66 | Sample files live in `apps/api/src/Tenure.Api/Samples/` and are copied to the publish output. Each file has one name, used as its key after the `sample/` prefix. The storage service resolves keys starting with `sample/` (for example `sample/receipt-hotel.png`) from that read-only folder and refuses to save or delete such keys. Every sample is created for this project: no real document, person, signature or logo, and each visibly marked "SAMPLE", except the demo roster's 40 pictures `person-NN.jpg` ([09-demo.md](09-demo.md) SEED-13), which show invented, drawn faces and carry no mark. Each is under 200 KB. |

## 8. Email

| ID | Requirement |
|---|---|
| HOST-70 | Only the API sends email, over SMTP, through one sender interface, using the SMTP library named in [06-tooling.md](06-tooling.md). No vendor email SDK and no email from the frontend. |
| HOST-71 | Email is on when `Tenure__Email__Host` is set and off otherwise. Two messages exist at launch: the invitation and the password reset. Each has a plain-text and an HTML body built on the server; every link is built from `Tenure__PublicUrl` (HOST-04). |
| HOST-72 | The endpoints that issue an invitation or a reset link (for an Admin acting on a person) always answer `200` with one of two bodies: `{ "delivery": "email" }` when the message was handed to the SMTP server, or `{ "delivery": "link", "link": "<url>", "expiresAt": "<UTC instant>" }` when email is off, the send failed, or the Organization is a demo organization. The interface then shows the link with a "Copy link" button, its expiry, and the text "Email is not set up on this server. Copy this link and send it to <name> yourself." (or "The email could not be sent…" after a failure). The link is shown only to the Admin who issued it, in that response, and never stored in plain form ([04-security.md](04-security.md) SEC-22) |
| HOST-73 | The SMTP send has a 10-second timeout and is not retried. A failure is logged at `Warning` with the SMTP status and without the recipient's address or the message body. |
| HOST-74 | A demo organization never sends email, whatever the configuration. Invitation and reset links are still issued there and shown to the Admin to copy (HOST-72); following one in a demo organization is refused with a page explaining that passwords are not set in the demo ([09-demo.md](09-demo.md) DEMO-42, [04-security.md](04-security.md) SEC-40, SEC-41) |
| HOST-75 | The self-service "Forgot password" page always answers "If an account exists for this address, a reset link has been sent. If you do not receive anything, ask an Admin for a reset link." It never reveals whether the address exists or whether email is configured. Without email it sends nothing |

## 9. Health and readiness

| ID | Requirement |
|---|---|
| HOST-80 | `GET /health/live` on the API returns `200` with body `Healthy` whenever the process can answer. It touches nothing else. |
| HOST-81 | `GET /health/ready` on the API runs `SELECT 1` against the database with a 2-second timeout and returns `200 Healthy` or `503 Unhealthy`. The body never contains details (no exception text, no host names). |
| HOST-82 | Both API health endpoints are anonymous, excluded from rate limiting and from request logging below `Warning`, and served on port 8080 outside `/api`, so they are reachable only on the private network. The web app's `/health` is HOST-25. |

## 10. Logging

| ID | Requirement |
|---|---|
| HOST-85 | The API logs with the framework's built-in JSON console formatter to standard output, one JSON object per line, timestamps in UTC. No logging library and no other sink. |
| HOST-86 | Default levels: `Default` from configuration (`Information`), `Microsoft.AspNetCore` and `Microsoft.EntityFrameworkCore` at `Warning`. One line per request at `Information` with method, route template, status code and duration; never the query string, body, cookies or headers. |
| HOST-87 | Each log line about a request carries the Organization id when one is known, never a person's name or email. |
| HOST-88 | No error-tracking or telemetry service of any kind, in either app. The one thing that can report anything is the optional visit counter of the public demo pages, off by default and pointed at the operator's own server ([09-demo.md](09-demo.md) DEMO-73, D86). |
| HOST-89 | The web container logs what Next.js prints by default and nothing more. |

## 11. Backup, restore and upgrades

### 11.1 Backup

A backup is two files: a database dump and an archive of the `files` volume. The session key ring is in the database, so the dump covers it. The repository ships `deploy/backup.sh` and `deploy/restore.sh`, each a short POSIX shell script with no rotation logic, run from the repository root.

| ID | Requirement |
|---|---|
| HOST-90 | `deploy/backup.sh [dir]` writes, into `dir` (default `./backups`), `tenure-<UTC timestamp>.dump` and `files-<UTC timestamp>.tar.gz`. It stops `web` and `api` first (`docker compose stop web api`), so the dump and the archive describe the same moment; takes the dump with `docker compose exec -T postgres pg_dump -U postgres -Fc tenure`; takes the archive with a one-off container on the file volume (`docker compose run --rm --no-deps --entrypoint tar api czf - -C /data/files .`); and starts `api` and `web` again whether or not a step failed. It exits non-zero if either step fails and removes a partial file. The guide says a backup takes the instance offline for its duration, gives a sample daily `cron` line for a quiet hour, and says to keep copies off the server |
| HOST-91 | `deploy/restore.sh <dump> <files archive>` restores into a stack whose `postgres` is running and whose `api` and `web` are stopped: the `tenure` database dropped and created again as the init script creates it (owner `tenure_migrator`, `CONNECT` for `tenure_app` only), `pg_restore -U postgres -d tenure --exit-on-error` from the dump, then the `files` volume emptied and the archive extracted into it with a one-off `docker compose run --rm --no-deps --entrypoint sh api -c 'find /data/files -mindepth 1 -delete && tar xzf - -C /data/files'`. Recreating the database is what makes a rollback after an upgrade possible: `--clean` would leave the tables that newer migrations added. It refuses to run while `api` is running. |
| HOST-92 | The guide tells the operator to back up before every upgrade and to prove a backup once by restoring it into a separate clone (a different Compose project name and port). |

### 11.2 Upgrades

1. Read the release notes of the target tag.
2. Back up (11.1).
3. `git fetch --tags && git checkout <tag>`.
4. `docker compose up -d --build`. `migrate` applies the new migrations first; if it fails, `api` does not start and the data is unchanged.
5. Check `docker compose ps` shows `api` and `web` healthy.

Until the first release is tagged, there are no tags or release notes yet: an instance runs `main`, and step 3 is `git pull` on `main`.

| ID | Requirement |
|---|---|
| HOST-93 | Releases are git tags `vMAJOR.MINOR.PATCH` with a changelog entry that names any manual step. Rolling back means checking out the previous tag and restoring the backup from step 2, because migrations are forward-only. |
| HOST-94 | A PostgreSQL major upgrade is never done by changing the image tag on an existing volume. The guide describes it as backup, new volume, new image, restore. |

## 12. Running behind a reverse proxy or a tunnel

Anything other than `localhost` needs HTTPS in front of Tenure: a reverse proxy (nginx, Caddy, Traefik) on the same host or a tunnel service. The proxy forwards everything to the web container's published port; it never routes to the API.

| ID | Requirement |
|---|---|
| HOST-95 | One public origin: the proxy forwards every path of one host name to the web container. `TENURE_PUBLIC_URL` is set to exactly that origin with `https://`. Serving the same instance under two host names is not supported (links and cookies use one). |
| HOST-96 | The client address. By default the API uses the address that connected to it, which is the web container's, so every visitor shares one rate-limit partition; it never reads `X-Forwarded-For` ([04-security.md](04-security.md) SEC-61). Behind a proxy the operator sets `TENURE_CLIENT_IP_HEADER` (passed to the API as `Tenure__Http__ClientIpHeader`) to a header the proxy always overwrites with the visitor's address (`X-Real-IP` with nginx's `proxy_set_header X-Real-IP $remote_addr`; `CF-Connecting-IP` behind Cloudflare, a Cloudflare Tunnel included). When it is set, the API takes the first valid IP address in that header, and only from a peer in the private address ranges (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `fc00::/7`, loopback); if the header is missing or invalid it uses the peer address. Per-address rate limits use this address. |
| HOST-97 | The guide warns: naming a header that the proxy does not overwrite, or naming one while the web port can be reached without passing through the proxy (`TENURE_BIND_ADDRESS` other than loopback or the proxy's private interface), lets any visitor choose their own address and escape every per-address limit; leaving it unset makes all visitors share one address, with or without a proxy, and the limits apply to everyone at once. |
| HOST-98 | The proxy must allow request bodies of at least 6 MB (uploads are 5 MB; nginx's default is 1 MB) and a read timeout of at least 30 seconds. |
| HOST-99 | Hardening the guide recommends, with an example `compose.override.yaml`: keep `no-new-privileges` (already in the file); add caps sized to the host, starting from `api` 1 CPU / 512 MB / 256 PIDs, `web` 0.5 CPU / 384 MB / 128 PIDs, `migrate` 0.5 CPU / 256 MB / 128 PIDs, `postgres` 1 CPU / 1 GB / 256 PIDs; keep `TENURE_BIND_ADDRESS=127.0.0.1` when the proxy runs on the same host. The PID cap counts threads and the .NET thread pool grows under load, so the API's cap is not set below 256. |

## Open points

None.
