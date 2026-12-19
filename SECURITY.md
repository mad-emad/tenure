# Security policy

## Reporting a vulnerability

Please report security problems **privately**, through GitHub's private vulnerability reporting:
open the repository's **Security** tab and choose **Report a vulnerability**. Do not open a public
issue, pull request or discussion for a security problem.

A useful report says what is affected, how to reproduce it, and what an attacker could do with it.

## What is in scope

- The API (`apps/api`) and the web app (`apps/web`).
- The self-hosting files: `compose.yaml`, the two Dockerfiles and the scripts in `deploy/`.
- The hosted public demo, **by report only**. Do not test against it: every visitor's demo
  organization belongs to someone else, so probing it, scanning it or trying to reach another
  visitor's data is out of bounds. Run your own instance (see [`docs/self-hosting.md`](docs/self-hosting.md),
  with `TENURE_DEMO_ENABLED=true` for the demo) and test there.

Out of scope: problems that need an operator to weaken the documented setup (for example exposing
the API or the database on a public port, or naming a client-address header the proxy does not
overwrite), and findings in third-party services or dependencies that are not exploitable through
Tenure.

## What to expect

- An acknowledgement within **7 days** of your report.
- An assessment, and a plan or a reason for declining, within **30 days**.
- A fix once the problem is confirmed, with credit if you want it: on `main` until the first
  release is tagged, and from then on in a release tag and its changelog entry.

Tenure is maintained by one person, so please allow for these times before disclosing anything
publicly.
