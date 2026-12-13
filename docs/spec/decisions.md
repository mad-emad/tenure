# Decisions log

Every decision the owner has made about Tenure, in the order it was settled, and the questions still open. The build specification is written from this file. Dates are absolute.

## Goals (owner's brief, 2026-12-02)

| # | Goal |
|---|---|
| G1 | Published as open source on the owner's GitHub. |
| G2 | One monorepo holding frontend and backend. |
| G3 | Code, frameworks, dependencies, libraries and packages on the latest stable release (no previews, betas or release candidates). |
| G4 | The code stays small and clean and follows sound coding principles. |
| G5 | Ready for self-hosting; shows off its tooling, coding skill, ease of navigation, clean folder structure and conventions. |
| G6 | No billing. A landing page with "Try demo" that generates data on the spot. The visitor can use the system as an admin and as an employee. |
| G7 | The specification is reviewed deeply for logic and business-rule errors, contradictions, and anything to change, add or delete. |
| G8 | One design language: consistent components, pages, sections, colours, padding, margins and radius; responsive on every screen; Daybreak A rolls out in stages (D80). |
| G9 | Lives at `hrms.madnest.studio`. English Daybreak A signature in auth (D80). |
| G10 | The development loop is fast from the start: tests and every test tool are chosen and configured for speed so AI agents are not bottlenecked. |
| G11 | Every part follows the conventions of its ecosystem. |
| G12 | Demo-grade: no over-engineering, no GitHub Actions. |
| G13 | Metadata and docs are current; the repository carries limits and rules for AI agents and strong writing and lint rules. |

## Settled

| # | Date | Decision |
|---|---|---|
| D1 | 2026-12-02 | New repository with a clean history. Structure and tooling are built fresh from this specification. See ADR 0001. |
| D2 | 2026-12-02 | The backend stays ASP.NET Core and the frontend stays Next.js, both upgraded to the latest stable release. See ADR 0003. |
| D3 | 2026-12-02 | Each visitor gets their own temporary demo organization, generated on the spot and deleted automatically after a period. See ADR 0002. |
| D4 | 2026-12-02 | "Try demo" shows no sign-in form. A provisioning screen tells the visitor what data is being generated; when it finishes the visitor chooses "Enter as Admin" or "Enter as Employee" and lands in the app signed in. A demo bar inside the app switches between the two roles afterwards. |
| D5 | 2026-12-02 | English only, but ready for right-to-left: logical CSS properties everywhere, enforced by lint. No i18n library for now. |
| D6 | 2026-12-02 | Scope: every module of the module list (D43) is built with its rules fixed. Dead or half-finished features are removed or completed according to their value; the list is approved by the owner item by item. |
| D7 | 2026-12-02 | The product is named **Tenure**. Known name collisions, accepted: a small Canadian employee-rewards startup uses the name, and the `tenure` npm package name and GitHub username are taken. The repository is `e-Naeim/tenure`. |
| D8 | 2026-12-02 | No Google sign-in and no Microsoft sign-in. Sign-in is email and password only. (This withdraws the Google part of goal G9 as first written.) |
| D9 | 2026-12-02 | The specification, glossary and ADRs live in this repository from the first commit. |
| D10 | 2026-12-02 | A visual reference for the identity is kept outside this repository. |
| D11 | 2026-12-02 | An independent review audits the scope before the specification is written; its findings become decisions here. |
| D12 | 2026-12-02 | The demo organization is a fictional mid-sized international company: about 50 to 60 employees, two legal companies and several departments, names from many nationalities, US dollars, a Monday-to-Friday week. No client names, no real holidays calendar of one country. |
| D13 | 2026-12-02 | Every visitor gets the same story (same people, structure and requests). All dates are computed relative to the day of provisioning, so the dashboard always looks current. |
| D14 | 2026-12-02 | Licence: MIT. |
| D15 | 2026-12-03 | No organization segment in application URLs (`/dashboard`, not `/<org>/dashboard`). The organization comes only from the session; a user belongs to exactly one organization. |
| D16 | 2026-12-03 | An administrator never sets a user's password. They issue a reset link or an invitation link and the user chooses the password. Where no outbound mail is configured (the demo), the link is shown to the administrator to copy. |
| D17 | 2026-12-03 | Check-in records time only: no browser geolocation, no reverse geocoding, no IP lookup, no third-party call. Work locations in the demo are seeded names. |
| D18 | 2026-12-03 | The employee record drops the health, blood-group, family-background and fingerprint fields. An employee edits only their own contact details, emergency contact and picture; an administrator changes everything else. |

| D19 | 2026-12-03 | Two kinds of account: Employee and Admin (no SuperAdmin, no Manager role). Anyone with direct reports approves their reports' leave requests and attendance corrections; an Admin approves everything; nobody approves their own request; the last Admin cannot be removed, demoted or suspended. |
| D20 | 2026-12-03 | A person sees their own pay. Among Admins, only holders of a separate compensation permission see other people's pay; the organization's first Admin holds it automatically. |
| D21 | 2026-12-03 | A demo organization lives 4 hours, then is deleted automatically. A returning visitor starts a fresh, identical one. |
| D22 | 2026-12-03 | Demo visitors cannot upload files; wherever a file is needed they pick from built-in samples. Self-hosted installations have real uploads. |

| D23 | 2026-12-03 | Uploaded files live on the server's disk (a volume) behind one storage interface. No S3 adapter at launch; no files in the database. |
| D24 | 2026-12-03 | First run for a self-hoster: a setup page that exists only while no organization exists, protected by a one-time code (from the environment if set, otherwise generated and printed once in the API log). It creates the organization and the first Admin. No credentials in configuration. |
| D25 | 2026-12-03 | No human-verification step before demo provisioning at launch, and no switch for one. Abuse is bounded by a per-address limit (3 new demos an hour), a global cap (about 200 live demo organizations) and a "busy" page. |
| D26 | 2026-12-03 | The backend targets .NET 11 (newest stable; same end-of-support date as .NET 10 LTS, 2028-11-14). .NET 10 is the fallback only if the foundation hits a blocking defect. |

| D27 | 2026-12-03 | Structure: every employee belongs to exactly one company and optionally one department. Departments belong to the organization and are shared by its companies. Business units are removed. |
| D28 | 2026-12-03 | An employee is never deleted, and there is no "delete employee" action in the interface or the API. Employment is ended (history kept, reactivation on rehire), and the wording says so. Every other record is really deleted, refused when in use. No generic soft delete, no recycle bin. |
| D29 | 2026-12-03 | A reporting manager or any Admin approves leave requests, attendance corrections and expense requests of direct reports. Loans, exits, document verification and marking an expense paid are Admin-only. |
| D30 | 2026-12-03 | Leave is counted on the server in working days of the employee's shift, skipping holidays. Half days (morning or afternoon, 0.5) are in the first release. |

| D31 | 2026-12-03 | Employee lifecycle: Invited → Active → Ended (Resigned, Terminated or Other). Actions: "End employment" (date and reason), "Reactivate", "Cancel invitation" (really removes a never-activated person with no history), "Suspend access" / "Restore access". The word "delete" is never used for people. |
| D32 | 2026-12-03 | Access concept. Two account kinds: Employee and Admin (an Admin is also an employee). "Manager" is not a role; it is derived from having direct reports. Three areas: **Me** (everyone), **My team** (people with direct reports), **Organization** (Admins). Routing: a manager's own request goes to their manager or an Admin; no manager means the Admins; nobody approves their own request; a sole Admin with no manager is approved automatically with an audit entry. |
| D33 | 2026-12-03 | The demo offers three people, not two roles: an HR Admin with the compensation permission, a team lead (Employee account, about four direct reports) and an individual contributor on that team. The visitor picks one after provisioning and switches from the demo bar. The seeded story links them (the contributor's leave waits for the team lead; the team lead's expense waits for the Admin). Replaces the two buttons of D4. |
| D34 | 2026-12-03 | The pay module is called "Compensation": each person's pay structure plus a read-only payslip preview for the current month. No pay periods, no pay runs. |
| D35 | 2026-12-03 | Loans are status-only in a fixed sequence (Waiting → Approved → Paid out → Completed, or Rejected); amount and terms are fixed once approved; no instalments. |

| D36 | 2026-12-03 | An approved attendance correction replaces the original check-ins; the removed times go into the approval's history entry. No "superseded" flag. |
| D37 | 2026-12-03 | A shift's "Shortfall allowance" is the minutes added to hours worked when deciding full day / half day / absent; it is never called "tolerance". No "late" / "left early" in the first release. |
| D38 | 2026-12-03 | Work on a public holiday stores the real hours; the day shows "Holiday" with the hours and the multiplier beside them. No payable-hours figure, no separate status. |
| D39 | 2026-12-03 | Leave year is the calendar year for everyone, with a proportional grant for mid-year joiners (rounded to the nearest half day). A yearly-reset policy drops unused days unless a carry-forward number is set; "never resets" allows accumulation. The yearly reset always runs; the monthly reset is removed. |

| D40 | 2026-12-03 | Nineteen business rules approved as a package: one time zone per organization; one currency per organization; system-assigned employee numbers; a directory card for everyone with private details limited to the person and Admins; over-balance paid leave refused, waiting requests reserve balance; leave cancellation (own waiting request; approver cancels approved future leave); live policy and announcement scope; server-clock check-in; "Incomplete" day for a forgotten check-out; attendance percentage with half day = 0.5 and approved leave excluded; one shift at a time; weekend per shift (Monday to Friday by default); exit approval sets the end date; expense states Waiting → Approved → Paid / Rejected; asset status follows the holder; documents verified or rejected once with system-computed expiry; HR records an offer answer once and "Hire" creates the employee; employee import is preview then all-or-nothing by employee number; praise never to oneself, visible to all, removable by giver or Admin. Their full wording is in the rules chapters per module. |
| D41 | 2026-12-03 | A full-day leave and check-ins cannot coexist on one day (leave not approved over check-ins; check-in refused on an approved full-day leave until it is cancelled). Half-day leave plus work is normal. Otherwise the day's label follows: holiday, leave, weekend, worked or absent. |
| D42 | 2026-12-03 | Only Admins post announcements; everyone comments, likes and mentions; the author edits; the author or an Admin deletes. |

| D43 | 2026-12-03 | Module list approved (68 rows). Build: sign-in and password flows, settings, organization settings, companies, departments, org chart, directory and profile, employee import (server-side), attendance, regularizations, shifts, holiday sets, leave policies and balances, compensation, loans, expenses, assets, employee and organization documents, candidates, announcements, praise, admin dashboard, audit trail, sign-in activity card, command search, theme, sidebar header. Complete: invitations, leave requests, job offers with "Hire", candidate tasks, exits, notifications, "My attendance" menu entry. Add: landing and demo, first-run setup, employee home, My team, payslip preview. Remove: Google and Microsoft sign-in, business units, fingerprint, location lookup, analytics stub, "Payroll summary", tutorials and videos, service worker, third-party telemetry, announcement email, unused attendance endpoints, user-list cache, unused effect components. Replace: browser uploads, frontend email, admin-set passwords, browser export. |
| D44 | 2026-12-03 | The About page and board members are kept, with invented content in the demo. |
| D45 | 2026-12-03 | Export is CSV and Excel, produced on the server; PDF is a print layout. No export library in the frontend. |
| D46 | 2026-12-03 | Company spreadsheet import is removed (import stays for employees). Comments on company and employee records are kept, in their own table. |

| D47 | 2026-12-03 | Visual identity choices: lavender-tinted thin lines kept; dashed status label everywhere (darker text), pill only for counts and tags; grey borderless card on sign-in screens only; framed page title on every page; the theme switch is the two-way sun-and-moon toggle everywhere (no three-way switch; first visit follows the device); user-chosen colours from a fixed set of eight; destructive red and grey helper text darkened slightly for contrast; favicon is a tile with "T"; radius stays 8 / 10 / 12 px. Look-changing proposals rejected. |
| D48 | 2026-12-03 | One confirmation dialog: type the record's name for irreversible deletes, plain confirmation otherwise. No password prompt. |
| D49 | 2026-12-03 | TypeScript 7 (latest stable). The linter and the API type generator are chosen from tools that work with it; `typescript-eslint` is out. The replacement stack is being verified from primary sources. |
| D50 | 2026-12-03 | PostgreSQL 18 everywhere (Compose, development, tests, hosted demo on the shared 18.7 instance). A dated exception to "latest"; revisit when the shared instance moves to 19. |

| D51 | 2026-12-03 | Architecture backbone approved: pnpm workspace (`apps/api`, `apps/web`), committed OpenAPI contract and generated TypeScript client, one API project with Minimal APIs and no mediator, feature folders with one file per use case, tenant isolation by query filter + tenant context + save interceptor with three guarding tests, deny-by-default authorization, cookie session (ASP.NET Identity), `TimeProvider`, schema-first entities; frontend route groups with a guarded admin group, one origin through a Next rewrite, no server actions, generated TanStack Query options, react-hook-form + zod, `nuqs`; `/api/v1` with server-side paging; lefthook hooks and one `pnpm verify` in place of CI; `AGENTS.md` at the root and per app; sixteen work packages with exclusive paths and a Departments reference slice first. |
| D52 | 2026-12-03 | Deployment without CI: `pnpm verify` passes locally, tag and push on the owner's go, Dokploy builds the tagged commit on the VPS, a one-shot `migrate` service (DDL role) runs before `api` and `web` (DML-only role), post-deploy checks, rollback to the previous tag. |
| D53 | 2026-12-03 | The demo company is called "Northstar Labs". The three demo people's names and the roster of about 56 employees are proposed in the specification and reviewed once by the owner. |
| D54 | 2026-12-03 | The interactive API reference sits behind a flag: off by default, on for the hosted demo. |
| D55 | 2026-12-03 | The landing page is designed later in Figma. The specification fixes only its behaviour (shown at `/` only when the demo is enabled; carries "Try demo"; a self-hosted `/` leads to sign-in or setup). |

| D56 | 2026-12-03 | Email: optional SMTP sent by the API; with no SMTP an Admin gets a link to copy; a demo organization never sends email; no mail is sent from the frontend. |
| D57 | 2026-12-03 | The specification in this repository is public and forward-looking: no reference to any other code base, secret or client. The audit registers stay in the owner's private workspace. |
| D58 | 2026-12-03 | Shape of the specification: one entry document (`docs/spec/README.md`) plus numbered chapters; an implementer reads the entry document and the chapters for their package. |
| D59 | 2026-12-03 | TypeScript 7 toolchain, from a verification run on 2026-12-03: Oxlint with `oxlint-tsgolint` for linting including type-aware rules, `eslint-plugin-boundaries` and a small local right-to-left rule loaded as Oxlint JS plugins, Oxfmt for formatting and Tailwind class sorting, `tsc` 7 through `next build` for type-checking, Orval for the API client with TanStack Query (Kubb as the alternative). `@hey-api/openapi-ts` and `openapi-typescript` crash on TypeScript 7 and are out. The fallback first named here was dropped by D71. |

| D60 | 2026-12-06 | Automatic approval: whenever no one other than the requester is eligible to decide a request, of any kind (including Admin-only decisions such as loans, exits and document checks), the request is approved automatically and an audit entry records why. Widens D32. |
| D61 | 2026-12-06 | No one acts on their own record through an Admin or compensation action: no deciding their own request, no suspending, ending, reactivating or cancelling their own record, no changing their own Compensation. Only a holder grants or removes the compensation permission, and the last holder cannot lose it. Exception (D64): recording facts about one's own auto-approved loan. |
| D62 | 2026-12-06 | Invitation and reset links in a demo organization are issued and shown to the Admin to copy (as D56 says for no SMTP), and following such a link is refused with a page explaining that passwords are not set in the demo. |
| D63 | 2026-12-06 | Candidate tasks: an Admin assigns a task to any employee (the feedback provider), who sees it under Me as a feedback request and records the feedback on that task only. Everything else in hiring stays Admin-only. |
| D64 | 2026-12-06 | When the only Admin's own loan is approved automatically, that Admin may record it as paid out and completed; each step writes an audit entry saying why. |
| D65 | 2026-12-06 | The grey input outline and the lavender lines keep their current colours (D47), as a deliberate, documented exception to the 3:1 non-text contrast guideline. Focus rings and text still meet WCAG 2.2 AA. |
| D66 | 2026-12-06 | Birthdays and work anniversaries are shown on the home page to anyone signed in, as day and month only, never the year or age. |
| D67 | 2026-12-06 | Deleting an employee document: an Admin may delete any document; the person may delete their own while it is Waiting or Rejected; every deletion writes an audit entry. |
| D68 | 2026-12-06 | Small rules approved as a package: no exit email; employee import accepts .xlsx only; organization currencies have two decimals; no cap on payable hours; nobody files a loan or an expense on someone else's behalf; an approved loan cannot be cancelled (reject it before approving); approved leave is cancelled whole and refiled, never partly; no proration when someone leaves or loses eligibility (accrued days stay). |

| D69 | 2026-12-06 | Draft-1 review points: "End employment" is allowed from Invited; no leave requests for a previous leave year (an Admin adjusts the balance); a loan's terms are its type, amount and reason; the demo names (roster, candidates, board, the three demo people) are approved as proposed. |

| D70 | 2026-12-06 | The invitation activation page greets the person by name and shows the organization's name before the password is set. It reads them from an anonymous `POST /api/v1/invitations/preview` with the token in the body, rate-limited like accepting an invitation; an unknown, used, revoked or expired token gets the same generic refusal as accepting; a demo organization's token is refused as D62 says. |
| D71 | 2026-12-06 | The typed-ESLint fallback (TypeScript 6 alias) is dropped. Linting is Oxlint with `oxlint-tsgolint` only; if a rule or plugin does not work under the pinned versions, a focused test or a native import ban replaces it, and the replacement is recorded as a decision. Amends D59. |
| D72 | 2026-12-07 | The README may link the hosted demo at `hrms.madnest.studio`; it is the only place a real domain may appear, and the deny-list keeps refusing it everywhere else. |
| D73 | 2026-12-07 | Accepted as built in WP-00 and WP-19: the licence holder is "Emad Naeim"; `SECURITY.md` promises an acknowledgement within 7 days and an assessment within 30; the commit-msg hook may take about 2 s (commitlint's start-up) instead of under 1 s; ESLint may sit in the lockfile as an unused peer of the boundaries plugin and its resolver, and is never run. |
| D74 | 2026-12-07 | Integrator, after WP-03: an audit action's `<entity>` part is the entity type in kebab case (`expense-request.approved`, `exit-request.withdrawn`), and only `employee.activated`, `approval.auto-approved` and `compensation.updated` are named otherwise (ACT-01). Pay changes are recorded on the employee, and the compensation filter of ACT-07 works by action name. Checks that compare a nullable column state `IS NOT NULL` themselves instead of relying on a sibling check (DM-72, DM-80, DM-74). |
| D75 | 2026-12-07 | Integrator, after reviews R1 and R2: a module writes no per-endpoint test for another organization's id, because the sweep of `04-security.md` covers every route (`05-architecture.md` §4 wins over the agent recipes); text cleaning (X-80) is one shared helper in `Common/` that every handler applies to every text input; custom field names are unique case-insensitively (DM-25, X-70); a module's `AccessMatrix.cs` and `SweepMap.cs` keep the `<Module>` type names (§8). |
| D76 | 2026-12-07 | Integrator, after FIX-R1: exports write an enum value as its member name in sentence case, not the web app's label, so there is one source of labels (X-52); Excel's quote prefix is how a leading apostrophe neutralizes a formula (X-54); the contract lists 413 on every endpoint that reads a body; AUTHZ-07's allow-list also names the files that only carry or create the account kind; tests may assert on structured log values, never on log text (TEST-33); an anonymous cross-site write answers 403 before authentication (SEC-27). |
| D77 | 2026-12-07 | Integrator, after WP-10: a nested route folder inherits its parent's `loading.tsx` (WEB-40); "the organization holds an amount" (ORG-04) means a non-zero amount in any money column, and each money module adds its table to Organization's currency-use check; free text is validated at the rules chapter's limit even where the column is wider (ORG-10 over DM-38); an export's audit event is recorded on the organization, labelled with the list and the row count (X-55). |
| D78 | 2026-12-07 | Integrator, after INT-04: a request with a method its route does not allow answers 405 with an `Allow` header and the `common.not_found` code, so §3.5 needs no new code; an enum in a query string binds by its camelCase value in any case and the contract lists camelCase values (API-61), through one platform convention, so a module declares a plain C# enum and writes no binding code. |
| D79 | 2026-12-07 | Integrator, after review R3: (1) **Profile tabs (M13).** Each other module's tab is `features/<module>/components/<module>-profile-tab.tsx`, exporting `<Module>ProfileTab({ employeeId })`. People's profile page places them in M13's order, as the shell places its slots (WEB-33). The integrator creates every tab as a stub with its final name and props, and the owning module replaces the body. The API decides which tabs show: the profile's `can` flags add `viewPay` (the compensation permission, or self) and `viewHistory` (Admin), and every other tab shows to everyone who sees the private profile. Each tab's own endpoint still enforces its access. (2) **PPL-13 with blank rows.** A blank number takes the next number from the counter, as the worked example shows. A number that already exists, or that appears in the same file, is skipped. After the commit, the counter follows PPL-13. (3) **X-48.** An Admin may edit their own employment fields through `Edit` (manager, dates, company). X-48 lists every self-action that is refused, and this is not one. |
| D80 | 2026-12-12 | Owner selected Daybreak A. First stage replaces the auth grid, framed auth heading and text-only auth wordmark with the monochrome sunrise, original signature and responsive form column. The owner placed the signature and theme switch over the artwork and chose a moonrise for dark mode. This supersedes D47 for the five auth routes. Other routes and the existing tab icon retain their current treatment until their own stage. No business rules or access changes. |

## Open

Each of these is waiting on the owner.

- The landing page design in Figma (D55).
- How implementation is organized and which models write which work packages (the owner decides this after the specification is done).
