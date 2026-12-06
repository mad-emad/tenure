# Tenure specification

Tenure is an open-source, self-hostable HR system for one organization: people and the reporting line, attendance, shifts and holidays, leave, compensation, loans, expenses, assets, documents, hiring, exits, announcements and praise. It is a single repository with two applications: an ASP.NET Core API (`apps/api`) and a Next.js web app (`apps/web`), backed by PostgreSQL. A public demo gives every visitor a private, seeded organization in one click.

This specification is everything an implementer needs to build Tenure. It is written for engineers and AI coding agents who build parts of the system in parallel, without access to the people who wrote it. If two chapters seem to disagree, or a case is not covered, do not guess: record it as described in [Gaps and disagreements](#gaps-and-disagreements).

Status: **draft 2**, under review. Requirement IDs are stable from this draft on.

## Reading order

Everyone reads, in this order:

1. This file.
2. [`GLOSSARY.md`](../../GLOSSARY.md): the domain vocabulary. The specification uses these words exactly.
3. [01 Product](01-product.md): what Tenure is, the access concept, every module, the navigation.
4. [02 Rules, cross-cutting](02-rules/cross-cutting.md): dates, money, paging, deletion, audit, export and the request conventions every module follows.
5. [04 Security](04-security.md): isolation between organizations and authorization. It applies to every endpoint, entity, page guard and background job.
6. [05 Architecture](05-architecture.md): where every file goes and how a feature is built, with a complete worked example.
7. [06 Tooling](06-tooling.md) and [07 Testing](07-testing.md): the tools, the hooks, `pnpm verify`, and the tests every change must carry.
8. [11 Work packages](11-work-packages.md): find your package; it names the further chapters you need.

Then, depending on the package: the rules chapter of your module, [03 Data model](03-data-model.md), [10 Interface](10-interface.md), [08 Self-hosting](08-self-hosting.md) or [09 Demo](09-demo.md).

## Chapters

| Chapter | Covers | Requirement prefixes |
|---|---|---|
| [01 Product](01-product.md) | Goals, scope, the access concept (account kinds, derived manager, the areas Me, My team and Organization, approval routing, compensation permission, employee lifecycle), the module register, navigation, deliberately absent features | `PROD` |
| [02 Rules](02-rules/) | Business rules, one file per module group (below) | per file |
| [03 Data model](03-data-model.md) | Every table, column, key, index and check; what the database guarantees | `DM` |
| [04 Security](04-security.md) | Authentication and sessions, organization isolation, authorization and the permission matrix, exposure, files, secrets, audit | `SEC`, `ISO`, `AUTHZ` |
| [05 Architecture](05-architecture.md) | Repository and app structure, the API contract, conventions of both stacks, the Departments reference slice | `ARCH`, `API`, `WEB` |
| [06 Tooling](06-tooling.md) | Versions, lint and format, hooks, scripts, agent guardrail files, hygiene | `VER`, `TOOL`, `AGENT` |
| [07 Testing](07-testing.md) | Test levels, tools, structural guards, per-module minimums, end-to-end journeys, time budgets | `TEST` |
| [08 Self-hosting](08-self-hosting.md) | Images, Compose, configuration, migrations and database roles, first-run setup, storage, email, health, backup, upgrades | `HOST`, `CFG` |
| [09 Demo](09-demo.md) | Provisioning a demo organization, the three demo people, the seeded story, lifetime, limits, what is disabled | `DEMO`, `SEED` |
| [10 Interface](10-interface.md) | Visual identity tokens, shared components, page rules, responsive and right-to-left rules, accessibility, frontend performance | `UI`, `A11Y`, `PERF` |
| [11 Work packages](11-work-packages.md) | The parallel build plan: packages, owned paths, dependencies, merge order | `WP` |
| [Decisions](decisions.md) | The owner's goals (G1-G13) and decisions (D1-D71), with their reasons | `G`, `D` |

### Rules chapters

| File | Covers | Prefixes |
|---|---|---|
| [cross-cutting](02-rules/cross-cutting.md) | Time zone, money, paging, deletion, concurrency, audit, export, attachments, custom fields, request conventions | `X` |
| [organization](02-rules/organization.md) | Organization settings, companies, departments, reporting line, org chart, About page | `ORG` |
| [people](02-rules/people.md) | Person record, employee numbers, invitations, lifecycle, access, directory, import, comments | `PPL` |
| [attendance](02-rules/attendance.md) | Check-in and check-out, day status, corrections, leave and attendance on one day | `ATT` |
| [shifts-and-holidays](02-rules/shifts-and-holidays.md) | Shifts, assignment over time, overnight shifts, holiday sets, holiday work | `SHF` |
| [leave](02-rules/leave.md) | Policies, leave year, accrual, proration, carry-forward, balances, requests, approval, cancellation | `LEAVE` |
| [compensation-and-loans](02-rules/compensation-and-loans.md) | Salary components, pay structure, payslip preview, loans | `COMP`, `LOAN` |
| [expenses](02-rules/expenses.md) | Expense categories, requests, approval, marking paid | `EXP` |
| [assets](02-rules/assets.md) | Asset register, assignment, return, history | `AST` |
| [documents](02-rules/documents.md) | Employee and organization documents, verification, expiry | `DOC` |
| [hiring](02-rules/hiring.md) | Candidates, tasks, offers, Hire | `HIRE` |
| [exits](02-rules/exits.md) | Resignations and terminations, last working day, recovery | `EXIT` |
| [announcements-and-praise](02-rules/announcements-and-praise.md) | Announcements, comments, likes, mentions, praise | `ANN`, `PRS` |
| [notifications](02-rules/notifications.md) | Every notification kind, the bell and the list | `NTF` |
| [dashboard-and-activity](02-rules/dashboard-and-activity.md) | Landing pages, Admin dashboard, home, My team, audit trail | `DASH`, `ACT` |

## How to read a requirement

- A requirement has a stable ID (`LEAVE-12`). IDs are never reused or renumbered. Cite the ID in code comments only where the reason is not obvious, and in test names where a test exists to prove one requirement.
- A requirement states one thing that must be true. "Must" is binding; "should" is the default you follow unless the requirement names when not to.
- Who may do something is always written with the same access words: **anyone signed in**, **self** (the person the record belongs to), **manager of the person** (their direct reporting manager), **Admin**, and **compensation permission** (an Admin who holds it). [04 Security](04-security.md) turns them into enforcement.
- One chapter owns each topic; others link to it instead of repeating it. When a rule and a code example differ, the rule wins.
- Anything not specified is out of scope. Tenure is demo-grade by design (goal G12): build the lightest thing that satisfies the requirements, and add no feature, layer or option they do not ask for.

## Gaps and disagreements

If two chapters disagree, or you need a decision the specification does not make, stop and record it in your work package's handover note (see [11 Work packages](11-work-packages.md)) with the requirement IDs involved. Do not pick silently. The owner settles it and the specification is amended, so the next implementer does not meet the same question.

## Open points

Every chapter lists its own open points with the rule that applies until it is settled; implementers follow that interim rule. This is the full list for draft 2.

The owner's review points of draft 1 are settled (D69).

**To verify while building** (each names the package that proves it):

| Point | Where |
|---|---|
| Exact Orval option names under TypeScript 7 | [05 Architecture](05-architecture.md) |
| Availability of each Oxlint rule, `next typegen`, and the time of typed lint in pre-commit | [06 Tooling](06-tooling.md) |
| A first-load JavaScript budget, set after the reference slice is measured | [10 Interface](10-interface.md) PERF-13 |

**Settled by default unless the owner objects:** separate `accounts` and `employees` tables (03); `en-US` formatting (10 UI-34); the two darkened colours (10, viewable on the UI-69 development page); the landing route's minimal content until the Figma design exists (05); keeping WP-11 whole and starting WP-20 after the modules (11).
