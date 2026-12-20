# Self-hosting Tenure

This guide is for the person who runs Tenure on their own server. It covers installing it, first-run
setup, configuration, email, putting it behind HTTPS, backups, upgrades and recovery. The behaviour
it describes is specified in [`spec/08-self-hosting.md`](spec/08-self-hosting.md).

## Contents

- [How an installation looks](#how-an-installation-looks)
- [What you need](#what-you-need)
- [Install](#install)
- [First-run setup](#first-run-setup)
- [Configuration](#configuration)
- [Email](#email)
- [Running behind a reverse proxy or a tunnel](#running-behind-a-reverse-proxy-or-a-tunnel)
- [Hardening](#hardening)
- [Back up](#back-up)
- [Restore](#restore)
- [Upgrade](#upgrade)
- [Operations](#operations)
- [Troubleshooting](#troubleshooting)

## How an installation looks

```text
browser ──HTTP──▶ web :3000 ──/api/*──▶ api :8080 ──▶ postgres :5432
                                         │
                                         └──▶ files volume (/data/files)
migrate (one-shot, before api) ─────────────▶ postgres
```

- **One public address.** The browser talks only to `web`. It serves the pages and forwards
  `/api/v1/*` to the API on the private Compose network. Only `web` publishes a port; `api` and
  `postgres` publish nothing.
- **`migrate`** runs once at every start, applies database migrations, and exits. `api` starts only
  after it succeeded.
- **Two named volumes** hold everything you must keep: `pgdata` (the database, including the keys
  that protect sessions) and `files` (uploaded documents, receipts and pictures).
- **Two database roles.** `migrate` connects as `tenure_migrator`, which owns the schema. The
  running API connects as `tenure_app`, which can read and write rows and nothing else, and can
  never change or delete the audit trail.

Tenure holds one organization per installation. There is no sign-up and no other way to create one:
the first Admin creates it on the setup page.

## What you need

- A Linux server (or any machine) with Docker Engine and the Docker Compose plugin.
- `git` and `openssl` to fetch the code and generate passwords.
- For anything other than a trial on your own machine: a domain name and HTTPS in front of Tenure,
  from a reverse proxy or a tunnel ([below](#running-behind-a-reverse-proxy-or-a-tunnel)).

Images are built on your server from the clone; the first build downloads the base images and
packages and takes several minutes. Run every command in this guide from the repository root. On
Windows, use Git Bash or WSL for the `deploy/` scripts.

## Install

```sh
git clone https://github.com/mad-emad/tenure tenure && cd tenure
cp .env.example .env
```

Releases will be tags `vMAJOR.MINOR.PATCH`. None has been tagged yet, so an installation runs
`main`, as cloned; once releases exist, check out the latest one (`git checkout <tag>`) before
the next step.

Open `.env` and set the three passwords. Generate each one with:

```sh
openssl rand -hex 24
```

| Key                           | What it is                                                                                   |
| ----------------------------- | -------------------------------------------------------------------------------------------- |
| `POSTGRES_PASSWORD`           | the database superuser `postgres`; used only by the database container, backups and restores |
| `TENURE_DB_MIGRATOR_PASSWORD` | `tenure_migrator`, the role that owns the schema; used only by `migrate`                     |
| `TENURE_DB_APP_PASSWORD`      | `tenure_app`, the role the running API uses                                                  |

**Use only letters and digits in these passwords.** Compose inserts them into connection strings,
where a `;` or `=` would break the string. The hex values `openssl rand -hex 24` prints are safe.
Compose refuses to start while any of the three is missing.

Then start Tenure:

```sh
docker compose up -d
docker compose ps          # wait until api and web show "healthy"
```

What the first start does:

1. Builds the `tenure-api:local` and `tenure-web:local` images from the clone.
2. `postgres` starts on an empty volume and runs `deploy/postgres/init/10-tenure.sh` once: it
   creates the `tenure` database and the two roles.
3. `migrate` applies the database migrations, logs their names and exits.
4. `api` starts, finds no organization, and writes a one-time setup code to its log.
5. `web` starts. Open <http://localhost:3000>: it shows the setup page.

By default the port is published on `127.0.0.1` only, so a fresh install is not reachable from the
network until you decide how to expose it.

## First-run setup

The setup page asks for a **setup code**, so that nobody who reaches the server before you can
claim it. Read it from the API log:

```sh
docker compose logs api | grep "First-run setup"
```

The line reads `First-run setup: open <address>/setup and enter the code XXXX-XXXX-XXXX-XXXX-XXXX`.
The code lives in memory only: restarting the API before setup prints a new one and the old one
stops working. If you prefer to choose the code yourself, set `TENURE_SETUP_CODE` in `.env` (at
least 16 characters) and run `docker compose up -d`.

After the code, the page asks for:

- the organization's name, **time zone** and **currency**: both are fixed for the organization,
  so choose them carefully;
- the legal name of the first company;
- your name, work email and password.

Setup creates the organization, its first company, a default shift and your Admin account, signs
you in and opens the dashboard. From then on `/setup` no longer exists. If you set
`TENURE_SETUP_CODE`, remove it from `.env` now; the API warns at every start until you do.

## Configuration

All configuration is in `.env`, read by `compose.yaml`. [`.env.example`](../.env.example) lists
every key with a comment. **An empty value means "use the default".** After a change, run
`docker compose up -d`; Compose recreates the services whose settings changed.

If a value is missing or malformed, the API stops at start with exit code 1 and logs one line that
names the setting (never its value). `docker compose logs api` shows it.

| Key                             | Default                 | Purpose                                                                                                                        |
| ------------------------------- | ----------------------- | ------------------------------------------------------------------------------------------------------------------------------ |
| `POSTGRES_PASSWORD`             | none, required          | the database superuser                                                                                                         |
| `TENURE_DB_MIGRATOR_PASSWORD`   | none, required          | the schema-owning role                                                                                                         |
| `TENURE_DB_APP_PASSWORD`        | none, required          | the API's role                                                                                                                 |
| `TENURE_PORT`                   | `3000`                  | host port that reaches the web container                                                                                       |
| `TENURE_BIND_ADDRESS`           | `127.0.0.1`             | host interface the port is published on; `0.0.0.0` exposes it to the network                                                   |
| `TENURE_PUBLIC_URL`             | `http://localhost:3000` | the address people type, without a path; base of every link Tenure builds; `https://` makes cookies `Secure`                   |
| `TENURE_SETUP_CODE`             | generated and logged    | your own setup code, at least 16 characters                                                                                    |
| `TENURE_SMTP_HOST`              | unset: no email         | SMTP server; setting it turns email on ([Email](#email))                                                                       |
| `TENURE_SMTP_PORT`              | `587`                   | SMTP port                                                                                                                      |
| `TENURE_SMTP_SECURITY`          | `StartTls`              | `StartTls`, `SslOnConnect`, or `None` (only for a local mail catcher)                                                          |
| `TENURE_SMTP_USERNAME`          | unset: no login         | SMTP user                                                                                                                      |
| `TENURE_SMTP_PASSWORD`          | none                    | SMTP password; required when a username is set                                                                                 |
| `TENURE_SMTP_FROM`              | none                    | sender, `Name <address>` or a bare address; required when a host is set                                                        |
| `TENURE_DEMO_ENABLED`           | `false`                 | turns on the public demo (landing page, `/demo`); closes first-run setup                                                       |
| `TENURE_DEMO_LIFETIME_HOURS`    | `4`                     | lifetime of a demo organization, 1 to 24                                                                                       |
| `TENURE_DEMO_MAX_LIVE`          | `200`                   | most live demo organizations at once, 1 to 2000                                                                                |
| `TENURE_DEMO_STARTS_PER_HOUR`   | `3`                     | new demos one visitor address may start in a rolling hour, 1 to 100                                                            |
| `TENURE_DEMO_CONCURRENT`        | `2`                     | demo provisionings that may run at once, 1 to 8                                                                                |
| `TENURE_DEMO_WRITES_PER_MINUTE` | `120`                   | writes one demo session may make per minute, 1 to 10000, or `0` for no limit                                                   |
| `TENURE_DEMO_VISITS_URL`        | unset: nothing counted  | address of your own Umami, to count visits to the public demo pages ([The demo](#the-demo))                                    |
| `TENURE_DEMO_VISITS_WEBSITE_ID` | none                    | the website's id in that Umami; required when the address is set                                                               |
| `TENURE_API_REFERENCE_ENABLED`  | `false`                 | serves the OpenAPI document at `/api/v1/openapi.json` and an interactive reference at `/api/v1/reference`                      |
| `TENURE_CLIENT_IP_HEADER`       | unset                   | header your proxy sets with the visitor's address; read [the warning](#the-visitors-address-and-rate-limits) before setting it |
| `TENURE_LOG_LEVEL`              | `Information`           | minimum API log level                                                                                                          |

Some things are deliberately not settings: the upload limit (5 MB per file; JPEG, PNG, WebP and
PDF), the demo's per-organization limits, and the session keys, which are stored in the database.
No setting creates a user: the first Admin is created on the setup page.

### The demo

`TENURE_DEMO_ENABLED=true` turns the instance into a public demo: the landing page offers "Try
demo", and each visitor gets a private, seeded demo organization that is deleted after its
lifetime. Demo organizations never send email and cannot upload files. Enabling the demo **closes
first-run setup**, so if you want a real organization and demos on one instance, complete setup
first and enable the demo afterwards.

To see how many people visit a public demo, point `TENURE_DEMO_VISITS_URL` and
`TENURE_DEMO_VISITS_WEBSITE_ID` at your own [Umami](https://umami.is). The landing page and the
`/demo` pages then report their page views to it, without a cookie and without a script from
another host; signed-in pages never report anything, and neither does a visitor who sends Do Not
Track. It is off by default.

## Email

Tenure sends two emails, both from the API: the invitation and the password reset. Email is off
until `TENURE_SMTP_HOST` is set. Without email nothing breaks: when an Admin invites someone or
issues a reset link, Tenure shows the link with a "Copy link" button, and the Admin sends it by
other means.

```sh
TENURE_SMTP_HOST=smtp.example.com
TENURE_SMTP_PORT=587
TENURE_SMTP_SECURITY=StartTls
TENURE_SMTP_USERNAME=tenure@example.com
TENURE_SMTP_PASSWORD=<your SMTP password>
TENURE_SMTP_FROM=Tenure <hr@example.com>
```

A send that fails is logged at `Warning` (with the SMTP status, without the recipient or the
message) and the Admin is shown the link instead. The "Forgot password" page always gives the same
answer, so it never reveals whether an address has an account.

**Trying email locally.** `compose.yaml` includes Mailpit, a mail catcher, behind the `mail`
profile. Set these values and start it with `docker compose --profile mail up -d`; caught messages
appear at <http://127.0.0.1:8025>.

```sh
TENURE_SMTP_HOST=mailpit
TENURE_SMTP_PORT=1025
TENURE_SMTP_SECURITY=None
TENURE_SMTP_FROM=tenure@localhost
```

## Running behind a reverse proxy or a tunnel

Anything other than `localhost` needs HTTPS in front of Tenure: a reverse proxy on the same host
(nginx, Caddy, Traefik) or a tunnel service. The proxy forwards **every path of one host name** to
the web container's published port. It never routes to the API.

1. Set `TENURE_PUBLIC_URL` to exactly that origin, with `https://` and no path, for example
   `https://hr.example.com`. Links in emails and the cookies' `Secure` flag come from this value,
   never from request headers. One instance under two host names is not supported.
2. Keep `TENURE_BIND_ADDRESS=127.0.0.1` when the proxy runs on the same host, so the web port
   cannot be reached around the proxy.
3. Allow request bodies of **at least 6 MB** (uploads are up to 5 MB; nginx's default is 1 MB) and a
   read timeout of **at least 30 seconds**.
4. Decide about the visitor's address ([next section](#the-visitors-address-and-rate-limits)).
5. Run `docker compose up -d`.

Tenure never redirects HTTP to HTTPS and sends no HSTS header itself: TLS ends at your proxy, and a
redirect inside Tenure would loop. Configure redirects and HSTS in the proxy if you want them.
HSTS in particular is set by the proxy, because the web container does not know the public URL.

An nginx server block, as an example (certificates omitted):

```nginx
server {
    listen 443 ssl;
    server_name hr.example.com;

    client_max_body_size 6m;
    proxy_read_timeout 60s;

    location / {
        proxy_pass http://127.0.0.1:3000;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;   # overwritten on every request
    }
}
```

With that block, set `TENURE_CLIENT_IP_HEADER=X-Real-IP`. Behind Cloudflare, a Cloudflare Tunnel
included, use `TENURE_CLIENT_IP_HEADER=CF-Connecting-IP`.

**On a local network without HTTPS.** For a trial you can set `TENURE_BIND_ADDRESS=0.0.0.0` and
`TENURE_PUBLIC_URL=http://<server address>:3000`. Sign-in works, because cookies are only marked
`Secure` when the public URL is `https://`, but passwords and sessions then cross the network in
clear text, and the API logs a warning saying so at every start. Use HTTPS for real use.

### The visitor's address and rate limits

Tenure limits sign-in attempts, setup attempts and demo starts **per visitor address**. Which
address it sees depends on `TENURE_CLIENT_IP_HEADER`:

- **Unset (the default).** The API uses the address that connected to it, which is always the web
  container's. Every visitor therefore shares **one** rate-limit partition: the limits apply to
  everyone at once, and a burst of failed sign-ins from one person can briefly lock out others. The
  API never reads `X-Forwarded-For`, because a client can send any value in it.
- **Set.** The API reads the visitor's address from the named header, only on requests that reach
  it from a private network address, and falls back to the connecting address when the header is
  missing or invalid.

> **Warning.** Name a header only if your proxy **always overwrites** it with the visitor's address,
> and only if the web port **cannot be reached without passing through the proxy**
> (`TENURE_BIND_ADDRESS` is `127.0.0.1` or the proxy's private interface). Otherwise any visitor can
> send the header with an address of their choosing and escape every per-address limit.

## Hardening

`compose.yaml` already runs every service with `no-new-privileges`, drops all Linux capabilities and
mounts a read-only root file system for `migrate`, `api` and `web`, and caps each container's logs
at three files of 10 MB. It sets no CPU, memory or process limits, because it cannot know your
hardware. Add them in a `compose.override.yaml` next to `compose.yaml`; Compose reads it
automatically. These starting values suit a small organization; size them to your host:

```yaml
# compose.override.yaml
services:
  api:
    cpus: 1
    mem_limit: 512m
    pids_limit: 256 # .NET's thread pool grows under load; do not go below 256
  web:
    cpus: 0.5
    mem_limit: 384m
    pids_limit: 128
  migrate:
    cpus: 0.5
    mem_limit: 256m
    pids_limit: 128
  postgres:
    cpus: 1
    mem_limit: 1g
    pids_limit: 256
```

Keep `TENURE_BIND_ADDRESS=127.0.0.1` whenever a proxy on the same host is in front.

## Back up

A backup is two files taken at the same moment: a database dump (which includes the session keys)
and an archive of the `files` volume.

```sh
deploy/backup.sh                 # writes into ./backups
deploy/backup.sh /srv/backups    # or into a directory of your choice
```

It writes `tenure-<UTC time>.dump` and `files-<UTC time>.tar.gz`. **Tenure is offline while it
runs**: the script stops `web` and `api` first, so the dump and the archive describe the same
moment, and starts them again afterwards, also when a step failed. It exits non-zero if either step
failed and leaves no half backup behind.

Run it daily at a quiet hour, for example with `cron` (`crontab -e`):

```text
30 3 * * * cd /srv/tenure && deploy/backup.sh /srv/backups >> /var/log/tenure-backup.log 2>&1
```

The script does not rotate or upload anything. **Keep copies off the server**: a backup on the
same disk is lost with the disk. Delete old files with your own retention rule.

**Back up before every upgrade**, and **prove a backup once** by restoring it into a separate
clone, as described next. A backup that has never been restored is a hope, not a backup.

## Restore

`deploy/restore.sh` restores both files into an installation whose `postgres` is running and whose
`api` and `web` are stopped. It refuses to run while `api` is running.

```sh
docker compose stop web api
deploy/restore.sh backups/tenure-<time>.dump backups/files-<time>.tar.gz
docker compose up -d
```

The `tenure` database is dropped, created again empty and filled from the dump, so it holds exactly
what the backup held, also after an upgrade added tables. The `files` volume is emptied and filled
from the archive.

### Prove a backup in a separate clone

Restore into a second copy of Tenure on the same server, with its own Compose project name (so it
gets its own volumes) and its own port:

```sh
git clone https://github.com/mad-emad/tenure tenure-restore-test && cd tenure-restore-test
git checkout <the commit your installation runs>   # git -C ../tenure rev-parse HEAD
cp ../tenure/.env .env
# The leading \n ends the last line of a .env that has no final newline; an empty line is harmless.
printf '\nCOMPOSE_PROJECT_NAME=tenure-restore-test\nTENURE_PORT=3001\n' >> .env
docker compose up -d postgres --wait
deploy/restore.sh ../tenure/backups/tenure-<time>.dump ../tenure/backups/files-<time>.tar.gz
docker compose up -d
```

Open <http://localhost:3001>, sign in and check your data and a few documents. Then remove the
copy and its volumes:

```sh
docker compose down -v && cd .. && rm -rf tenure-restore-test
```

## Upgrade

Until the first release is tagged, an installation follows `main`: there are no release notes
yet, so read the commits since your current one (`git log HEAD..origin/main` after
`git fetch`), and in step 3 run `git pull` instead of checking out a tag.

1. Read the release notes of the target tag. Each one names any manual step.
2. [Back up](#back-up).
3. Fetch and check out the release:

   ```sh
   git fetch --tags && git checkout <tag>
   ```

4. Rebuild and restart:

   ```sh
   docker compose up -d --build
   ```

   `migrate` applies the new migrations first. If it fails, `api` does not start and your data is
   unchanged.

5. Check that `docker compose ps` shows `api` and `web` healthy.

**Rolling back** means checking out the previous tag (before the first release, the commit you
ran before the upgrade) and restoring the backup from step 2: migrations only move forward, so the
new schema cannot be undone in place.

```sh
git checkout <previous tag or commit>
docker compose stop web api
deploy/restore.sh backups/tenure-<time>.dump backups/files-<time>.tar.gz
docker compose up -d --build
```

### A new PostgreSQL major version

When a release moves the database to a new PostgreSQL major version, **never** just start the new
image on the old volume: a major version cannot read another major's data files. Move the data with
a backup and a restore into a new volume instead:

```sh
deploy/backup.sh                                   # on the old release, then prove it (above)
docker compose down
docker volume rm tenure_pgdata                     # only after the backup is proven
git fetch --tags && git checkout <tag>             # before the first release: git pull
docker compose build
docker compose up -d postgres --wait               # new volume, new version; roles are created again
deploy/restore.sh backups/tenure-<time>.dump backups/files-<time>.tar.gz
docker compose up -d
```

The volume name is `<project>_pgdata`; the project is `tenure` unless you set
`COMPOSE_PROJECT_NAME`. `docker volume ls` shows it.

## Operations

### Logs

```sh
docker compose logs -f api      # one JSON object per line, UTC timestamps
docker compose logs -f web
docker compose logs migrate     # the migrations applied at the last start
```

The API never logs passwords, tokens, cookies, request bodies or configuration values, and request
lines carry the organization's id, never a person's name or email. Tenure sends no telemetry and
uses no error-tracking service; only a public demo can count its visits, and only if you
[set that up](#the-demo).

### Health

`docker compose ps` shows each service's health. Compose checks them itself: the API's readiness
check reaches the database, and the web container answers `GET /health` with `ok`, which a monitor
outside the server can call through your public address. The API's own health endpoints are only
reachable on the private network.

### Change a database password

The first-start script runs only once, when the database volume is empty, so a password changes in
the database first and in `.env` second. `\password` asks for the new value without echoing it or
writing it to your shell history:

```sh
docker compose exec postgres psql -U postgres -d tenure
```

```text
tenure=# \password tenure_app
tenure=# \q
```

Then put the same value in `TENURE_DB_APP_PASSWORD` in `.env` and run `docker compose up -d`. Use
`\password tenure_migrator` with `TENURE_DB_MIGRATOR_PASSWORD`, and `\password postgres` with
`POSTGRES_PASSWORD`, in the same way. Letters and digits only.

### A locked-out Admin

If every Admin has lost access and email is not configured, issue a one-time password-reset link
from the server:

```sh
docker compose run --rm api reset-link --email admin@example.com
```

It prints a link built from `TENURE_PUBLIC_URL`, valid for one hour and for one use, and records the
event in the audit trail. It never prints or changes a password. It exits with code 2 if no active
user has that email.

## Troubleshooting

| Symptom                                                                      | Cause and fix                                                                                                                                                                                              |
| ---------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `docker compose up` stops with `required variable ... is missing a value`    | A password is not set in `.env`.                                                                                                                                                                           |
| `api` and `web` never start; `docker compose ps -a` shows `migrate` exited 1 | A migration failed. `docker compose logs migrate` names it. Your data is unchanged; fix the cause (often a password mismatch, see below) and run `docker compose up -d` again.                             |
| `migrate` or `api` logs `password authentication failed`                     | `.env` and the database disagree, usually because the passwords in `.env` were changed after the first start. Change them in the database as in [Change a database password](#change-a-database-password). |
| `api` restarts and its log names a setting                                   | A value in `.env` is missing or malformed; the log line says which and why.                                                                                                                                |
| `api` logs `Database schema is behind this version of Tenure`                | `migrate` did not run for this version. Run `docker compose up -d`, which runs it first.                                                                                                                   |
| The setup page rejects the code                                              | The API restarted and printed a new code. Read the latest one with `docker compose logs api \| grep "First-run setup"`.                                                                                    |
| `/setup` shows "not found"                                                   | Setup is done, or `TENURE_DEMO_ENABLED=true` closed it.                                                                                                                                                    |
| Sign-in seems to succeed but you stay signed out                             | `TENURE_PUBLIC_URL` starts with `https://` while you open Tenure over plain `http`, so the browser drops the `Secure` cookie. Open it at the configured address.                                           |
| Links in invitation or reset emails point to the wrong address               | `TENURE_PUBLIC_URL` is not the address people use.                                                                                                                                                         |
| Uploads fail behind the proxy with `413`                                     | The proxy's body limit is below 6 MB.                                                                                                                                                                      |
| Everyone gets "too many attempts" at once                                    | No `TENURE_CLIENT_IP_HEADER` is set, so all visitors share one address. Set it as described in [The visitor's address](#the-visitors-address-and-rate-limits).                                             |
| `docker compose up` says the port is already allocated                       | Another program uses port 3000. Set `TENURE_PORT`.                                                                                                                                                         |
