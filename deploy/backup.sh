#!/bin/sh
# Backs up Tenure: a database dump and an archive of the files volume, taken at the same moment
# (docs/self-hosting.md, "Back up"). Run from the repository root:
#   deploy/backup.sh [dir]        # dir defaults to ./backups
# Tenure is offline while it runs: `api` and `web` are stopped first and always started again.
set -u
# The dump and the archive hold every person's data, so only their owner may read them.
umask 077
# Git Bash on Windows would rewrite the container paths below into Windows paths.
export MSYS_NO_PATHCONV=1

dir=${1:-./backups}
stamp=$(date -u +%Y%m%dT%H%M%SZ)
dump="$dir/tenure-$stamp.dump"
archive="$dir/files-$stamp.tar.gz"

mkdir -p "$dir" || exit 1
failed=0

if docker compose stop web api; then
  if ! docker compose exec -T postgres pg_dump -U postgres -Fc tenure >"$dump"; then
    echo "backup: the database dump failed" >&2
    rm -f "$dump"
    failed=1
  elif ! docker compose run --rm --no-deps -T --entrypoint tar api czf - -C /data/files . >"$archive"; then
    echo "backup: the files archive failed" >&2
    # A dump without its archive is not a backup.
    rm -f "$dump" "$archive"
    failed=1
  fi
else
  echo "backup: could not stop web and api" >&2
  failed=1
fi

docker compose start api web || failed=1

if [ "$failed" -ne 0 ]; then
  exit 1
fi
echo "backup: wrote $dump and $archive"
