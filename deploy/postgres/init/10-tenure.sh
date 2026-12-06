#!/bin/sh
# Creates the `tenure` database and its two roles (docs/spec/08-self-hosting.md section 5.2).
# The postgres image runs this once, when the data volume is empty; it never runs again, so a
# later password change is an `ALTER ROLE` (docs/self-hosting.md).
#
# psql reads the passwords from the environment with \getenv, so they never appear on a
# command line that `ps` can show.
set -eu

psql -v ON_ERROR_STOP=1 --no-psqlrc --username "${POSTGRES_USER:-postgres}" --dbname postgres <<'SQL'
\getenv migrator_password TENURE_DB_MIGRATOR_PASSWORD
\getenv app_password TENURE_DB_APP_PASSWORD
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
SQL
