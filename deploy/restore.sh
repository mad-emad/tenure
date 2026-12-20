#!/bin/sh
# Restores a backup made by deploy/backup.sh (docs/self-hosting.md, "Restore"). Run from the
# repository root, with `postgres` running and `api` and `web` stopped:
#   docker compose stop web api
#   deploy/restore.sh backups/tenure-<stamp>.dump backups/files-<stamp>.tar.gz
#   docker compose up -d
set -u
# Git Bash on Windows would rewrite the container paths below into Windows paths.
export MSYS_NO_PATHCONV=1

if [ "$#" -ne 2 ]; then
  echo "usage: deploy/restore.sh <dump> <files archive>" >&2
  exit 2
fi
dump=$1
archive=$2
for file in "$dump" "$archive"; do
  if [ ! -f "$file" ]; then
    echo "restore: $file does not exist" >&2
    exit 2
  fi
done

if [ -n "$(docker compose ps -q --status running api)" ]; then
  echo "restore: api is running; stop it first: docker compose stop web api" >&2
  exit 1
fi
if [ -z "$(docker compose ps -q --status running postgres)" ]; then
  echo "restore: postgres is not running; start it first: docker compose up -d postgres" >&2
  exit 1
fi

# The database is created again empty, as deploy/postgres/init made it, so tables that a newer
# migration added cannot survive a rollback or block the restore.
if ! docker compose exec -T postgres psql -v ON_ERROR_STOP=1 --no-psqlrc -U postgres -d postgres <<'SQL'
DROP DATABASE IF EXISTS tenure WITH (FORCE);
CREATE DATABASE tenure OWNER tenure_migrator;
REVOKE ALL ON DATABASE tenure FROM PUBLIC;
GRANT CONNECT ON DATABASE tenure TO tenure_app;
SQL
then
  echo "restore: the database could not be recreated" >&2
  exit 1
fi
if ! docker compose exec -T postgres pg_restore -U postgres -d tenure --exit-on-error <"$dump"; then
  echo "restore: the database restore failed" >&2
  exit 1
fi
# Files written after the backup belong to no restored record, so the volume is emptied first.
if ! docker compose run --rm --no-deps -T --entrypoint sh api -c 'find /data/files -mindepth 1 -delete && tar xzf - -C /data/files' <"$archive"; then
  echo "restore: the files restore failed" >&2
  exit 1
fi
echo "restore: done; start Tenure with: docker compose up -d"
