# 01 Product

This chapter is the map of Tenure. It says what the product is and who it is for, what is in and out of scope, how access works (the two account kinds, the derived manager, the three areas, approval routing, the compensation permission and the employee lifecycle), which modules exist and what each one does, and how the navigation follows from the three areas. Read it first, before the chapters for the area you are changing, so that any feature can be placed in the product. The business rules of each module are in `02-rules/`; this chapter names modules and access, it does not restate their rules.

Requirement IDs in this file use the prefix `PROD`.

## 1. What Tenure is

Tenure is an open-source, self-hostable HR management system for one employer at a time. An **Organization** installs it (or, on the public site, a **Visitor** gets a temporary **demo organization**), records its companies, departments and people, and runs everyday HR work in one place: attendance and check-in, leave, compensation, loans, expenses, assets, documents, hiring, exits, announcements and praise.

It is built as one public repository with an ASP.NET Core API and a Next.js web app. It is demo-grade (goal G12): complete enough to run a real small organization, light enough that the code stays easy to read.

### 1.1 Who it is for

| Audience | What they need from Tenure |
|---|---|
| Employees of an organization | Check in and out, request leave, file expenses, see their own pay and documents, read announcements, give praise. |
| People with direct reports (managers) | Approve their team's leave, attendance corrections and expenses; see who on the team is away. |
| HR staff (Admins) | Run the organization: people, structure, policies, shifts, compensation, approvals, documents, hiring, exits, settings. |
| Self-hosters | Install with Docker Compose, create the organization on a first-run setup page, keep their data on their own disk. See `08-self-hosting.md`. |
| Visitors to the public site | Press "Try demo", get a private demo organization filled with a realistic story, and use it as three different people. See `09-demo.md`. |

### 1.2 Goals

The owner's goals, in short (the full list is in [decisions.md](decisions.md)):

- Open source under the MIT licence, one monorepo, latest stable versions (G1–G3, D14).
- Small, clean code that follows each ecosystem's conventions (G4, G11).
- Ready to self-host; the repository shows careful tooling, structure and conventions (G5, G13).
- A public demo with no billing: "Try demo" generates a private organization on the spot (G6).
- Every business rule inspected and fixed (G7).
- One design language with one visual identity, responsive on every screen (G8; see `10-interface.md`).
- Hosted at `tenure.madnest.studio`, with a text-only English wordmark "Tenure" and no logo (G9).
- A fast development loop and no over-engineering (G10, G12).

## 2. Scope

### 2.1 In scope

- Every record belongs to exactly one Organization, and a person belongs to exactly one Organization (D15). One real Organization per installation, plus any number of demo organizations when the demo is enabled.
- Every module listed in section 4 with the status "carried over", "completed" or "new".
- English only, ready for right-to-left (D5): see `10-interface.md`.
- Sign-in by email and password only (D8).
- File uploads stored on the server's disk in a self-hosted installation; built-in sample files in the demo (D22, D23).
- Email sent by the API through optional SMTP; without SMTP, a link to copy (D56).
- Export of lists as CSV and Excel produced on the server; a print layout instead of PDF (D45).

### 2.2 Out of scope

These are deliberately absent. Do not build them, and do not leave hooks for them. The full list with reasons is section 7.

- Billing, plans or payments of any kind (G6).
- Pay periods, pay runs, payroll processing, payslip generation as a stored document, tax calculation (D34).
- Loan instalment schedules or repayment deductions (D35).
- Single sign-on, Google sign-in, Microsoft sign-in, social sign-in (D8).
- Several organizations per user, an organization switcher, or an organization segment in URLs (D15).
- Translations or an i18n library (D5).
- Offline use or a service worker.
- Location, device or biometric data at check-in (D17, D18).
- A generic recycle bin or soft delete (D28).

## 3. Access concept

This section is the single source for who may use what. `04-security.md` turns it into the enforcement mechanism; the rule files in `02-rules/` say per action who may do it, using only the access words defined here.

### 3.1 Access words

Every rule in the specification that says who may do something uses exactly these words.

| Word | Meaning |
|---|---|
| **anyone signed in** | Any person with an active session in the Organization, whatever their account kind. |
| **self** | The person the record belongs to (their own leave request, their own profile, their own payslip). |
| **manager of the person** | The person's direct reporting manager: the one person named as their reporting manager. Not a skip-level manager, not a department head. |
| **Admin** | A person whose account kind is Admin. |
| **compensation permission** | An Admin who holds the compensation permission. |

### 3.2 Account kinds

**PROD-01.** Every person has exactly one account kind: **Employee** or **Admin** (D19). There is no SuperAdmin, no Manager role, no custom roles and no per-feature permission list. The only extra grant is the compensation permission (section 3.6).

**PROD-02.** An Admin is also an employee. An Admin has their own profile, shift, attendance, leave, expenses, loans, documents and payslip, and uses the Me area exactly as an Employee does (D32).

**PROD-03.** Only an Admin changes a person's account kind. The change takes effect on the person's next request; it does not need them to sign in again.

**PROD-04.** The Organization always keeps at least one Admin whose access is active. An action that would leave no such Admin is refused with a clear message: changing the last Admin to Employee, suspending their access, or ending their employment (D19). The reason: an Organization without an active Admin can no longer be managed by anyone.

### 3.3 The manager is derived, never assigned

**PROD-05.** A person is a **manager** if, and only if, at least one Active or Invited person names them as reporting manager. "Manager" is never stored as a role or a flag; it is computed from the reporting line whenever it is needed (D32). Employees and Admins can both be managers.

**PROD-06.** Each person names at most one reporting manager. The reporting manager must be a person of the same Organization, must not be the person themselves, and must not create a cycle (A reports to B, B reports to A). Who may set it and the validation details are in the people rules of `02-rules/`.

**PROD-07.** Manager rights reach only direct reports. A manager of a manager has no rights over the second level through the reporting line (they may still have them as an Admin).

**PROD-08.** A manager sees about each direct report, read-only in the My team area: the directory card, the report's leave requests and leave balances, the report's attendance days and attendance corrections, and the report's expense requests; and decides the request kinds of section 3.5 that managers decide. A manager does **not** see a report's pay, loans, documents, private personal details or exit requests, unless the manager is also an Admin (and, for pay, holds the compensation permission).

### 3.4 Three areas

The application has three areas (D32). An area is a set of screens with a shared audience; it is also a group in the navigation (section 5).

**PROD-09.** The three areas, their audience and their content:

| Area | Who sees it | What it contains |
|---|---|---|
| **Me** | anyone signed in | Employee home; own check-in and check-out; own attendance and attendance corrections; own leave requests and balances; own expenses; own loans; own documents; own assets; own payslip preview; own resignation; feedback requests (when the person is the feedback provider of a candidate task, D63); own profile and account settings. Also the shared company screens everyone uses: announcements, praise, the directory, the org chart, company documents and the About page. |
| **My team** | people with at least one direct report (managers) | The team's waiting requests (leave, attendance corrections, expenses) to approve or reject; who on the team is away today and this week; the team calendar (leave and holidays of direct reports by month); the team's attendance days, read-only; the list of direct reports with links to their directory cards. |
| **Organization** | Admins | People (directory with private details, add, import, invitations, lifecycle actions, account kinds); structure (companies, departments, reporting lines); attendance management and all attendance corrections; shifts and holiday sets; leave policies, balances and all leave requests; compensation (only with the compensation permission); loans; expenses; assets; employee documents and document types; organization documents and folders; hiring (candidates, offers, tasks); exits; the organization dashboard; the audit trail; organization settings, and editing the About page and board members. |

**PROD-10.** An area is never shown to someone outside its audience: not in the navigation, not in command search, not in the dashboard, not by typing the URL. A request for a screen outside the viewer's areas renders the standard "not found" page, not a "forbidden" page, so the existence of Organization screens is not advertised. The API refuses the underlying calls independently of the interface (`04-security.md`); hiding a menu entry is never the protection.

**PROD-11.** The My team area appears as soon as a person gains a first direct report and disappears when the last one leaves, without any setting being changed.

### 3.5 Approval routing

Approvals apply to these request kinds. Who may approve each kind is fixed by D29:

| Request kind | Who may decide it |
|---|---|
| Leave request | manager of the person, or an Admin |
| Attendance correction | manager of the person, or an Admin |
| Expense request (approve or reject) | manager of the person, or an Admin |
| Marking an approved expense as paid | Admin |
| Loan request | Admin |
| Exit (resignation or termination) | Admin |
| Document verification | Admin |

**PROD-12.** Nobody decides their own request: not as a manager, not as an Admin. This holds even when the person holds every other right (D19, D61). The one exception: when the only Admin's own loan was approved automatically, that Admin records it as paid out and completed, each step audited with the reason (D64; [compensation-and-loans.md](02-rules/compensation-and-loans.md)).

**PROD-13.** The set of people who may decide a request (the **eligible deciders**) is computed when the request is decided, not when it is filed, so a change of manager or of Admins takes effect for requests already waiting. The routing table:

| Situation of the requester | Eligible deciders for a "manager or Admin" kind | Eligible deciders for an "Admin" kind |
|---|---|---|
| Has a reporting manager (whether or not the requester is themselves a manager or an Admin) | Their reporting manager and every Admin, minus the requester | Every Admin, minus the requester |
| Has no reporting manager | Every Admin, minus the requester | Every Admin, minus the requester |
| Has no reporting manager and is the only Admin | Nobody: X-47 applies | Nobody: X-47 applies |
| Has a reporting manager who is not an Admin, and is the only Admin | Their reporting manager | Nobody: X-47 applies |

Eligible deciders are defined in [cross-cutting.md](02-rules/cross-cutting.md) X-47 (activated, not suspended, employment not ended; the requester and, for a termination, its filer excluded).

**PROD-14.** When no one is an eligible decider, the request is approved automatically under [cross-cutting.md](02-rules/cross-cutting.md) X-47 (D60). This applies to every request kind, the Admin-only kinds included.

**PROD-15.** A waiting request notifies its approvers once when it is filed, as [notifications.md](02-rules/notifications.md) NTF-07 defines. It appears in the My team approvals of the requester's manager and in the Organization list of that module for every Admin.

**PROD-16.** When two eligible deciders act on the same waiting request, the first decision wins and the second receives a clear "already decided" message; the request is never decided twice.

### 3.6 The compensation permission

**PROD-17.** A person always sees their own pay structure and their own payslip preview (D20).

**PROD-18.** Seeing or changing other people's pay requires the compensation permission. "Pay" means a person's pay structure (the salary components assigned to them and their amounts), their payslip preview and any pay column in an export. An Admin without the permission does not see the Compensation entry in the navigation, does not see pay on profiles, and gets no pay fields from the API (D20).

**PROD-19.** The compensation permission exists only on Admin accounts. The first Admin of an Organization (created by first-run setup, or the HR Admin of a demo organization) holds it automatically. Changing a holder's account kind to Employee removes the permission.

**PROD-20.** Only a holder of the compensation permission grants or revokes it, and only on another Admin, never on themselves (D61). The last holder cannot lose it: revoking it, changing their account kind, suspending their access or ending their employment is refused while they are the only holder. The reason: otherwise no one could ever see or set pay again. A holder never changes their own pay structure ([cross-cutting.md](02-rules/cross-cutting.md) X-48).

**PROD-21.** Managing the catalogue of salary components (their names and kinds) also requires the compensation permission, because it changes everyone's pay.

### 3.7 Employee lifecycle

A person is never deleted (D28). The lifecycle has three states and an access switch that is independent of the state (D31).

**PROD-22.** Lifecycle states:

| State | Meaning | Can sign in |
|---|---|---|
| **Invited** | The person exists in the Organization but has not yet chosen a password through their invitation link. | No |
| **Active** | The person is employed and has activated their account. | Yes, unless access is suspended |
| **Ended** | Employment has ended. The record and all its history are kept. Each ending records a date and a reason: **Resigned**, **Terminated** or **Other**. | No |

Access suspension is a separate yes/no on an Active person: **access suspended** blocks sign-in and ends their sessions, without ending employment.

**PROD-23.** Lifecycle actions, with their exact labels. These labels are used everywhere: buttons, menus, confirmation dialogs, audit entries, API operation names in plain form. The word "delete" is never used for a person.

| Action (label) | From | To | Who | What it does |
|---|---|---|---|---|
| **Send invitation** (on creation) / **Resend invitation** | Invited | Invited | Admin | Issues a single-use invitation link with an expiry, sent by email when SMTP is configured, otherwise shown to the Admin to copy. A resend replaces the previous link. In a demo organization the link is shown to copy and following it is refused (D62). |
| Activation (the person's own step) | Invited | Active | self, through the invitation link | The person chooses their password; the account becomes Active. |
| **Cancel invitation** | Invited | (removed) | Admin | Really removes a person who never activated and has no history as [people.md](02-rules/people.md) PPL-48 defines it. Refused, with the reason, otherwise; use "End employment" then. |
| **End employment** | Invited or Active | Ended | Admin | Asks for the last working day and the reason (Resigned, Terminated, Other). Until that day has passed in the Organization's time zone the person keeps working normally; from the next day they are Ended and cannot sign in. An approved exit request performs the same action (exits module). |
| **Reactivate** | Ended | Active | Admin | Rehires the person with a new start date. History before the ending is kept and shown. If they never activated an account, the result is Invited and an invitation is issued instead. |
| **Suspend access** | Active | Active, access suspended | Admin | Blocks sign-in immediately and signs the person out everywhere. Employment, shift, leave and approvals continue. |
| **Restore access** | Active, access suspended | Active | Admin | Allows sign-in again. |

**PROD-24.** An end date may be in the past (recording an ending that already happened), today, or in the future. A future ending can be changed or removed by an Admin until the date has passed; removing it leaves the person Active.

**PROD-25.** Protections that override the table: the last active Admin and the last holder of the compensation permission cannot be suspended or ended (PROD-04, PROD-20). These actions are never offered on one's own record: an Admin cannot suspend, restore, end, reactivate or cancel themselves, or change their own account kind, compensation permission or pay ([cross-cutting.md](02-rules/cross-cutting.md) X-48, D61). The self-service edits of M13 (own contact details, emergency contact and picture) remain. The reason: a person acting on their own record through an Admin power is always either a mistake or a conflict of interest, and another Admin can do it when it is meant.

**PROD-26.** An Ended person's records remain visible to the people who could see them before (an Admin can open the profile and its history; the person's past leave still counts in reports). An Ended person does not appear in pickers for new work (approver, reporting manager, asset holder, mention, praise recipient), is shown with an "Ended" status label in lists, and is excluded from headcount and from "who is away".

**PROD-27.** Everything other than a person is really deleted when deleted, and the deletion is refused with the reason when the item is in use (for example a department that still has people, a leave policy assigned to someone). There is no soft delete and no recycle bin (D28). Deletion always goes through the one confirmation dialog of `10-interface.md`.

## 4. Modules

### 4.1 Status words

| Status | Meaning for the build |
|---|---|
| **Carried over** | Built with its business rules as fixed in `02-rules/`. |
| **Completed** | Built in full, including the pieces named in its row. |
| **New** | The feature does not exist yet. |
| **Replaced** | The need stays; the mechanism changes as described. |
| **Removed** | Not built. Listed in section 7. |

### 4.2 Module register

The `#` column is a stable module number used by other chapters.

| # | Module | Status | Area | Notes for the build |
|---|---|---|---|---|
| M01 | Sign-in, sign-out, forgotten and reset password | Carried over | public | Email and password only; mechanism in `04-security.md`. |
| M02 | Invitations and account activation | Completed | Organization, public | Single-use invitation token with expiry; "Resend invitation"; email from the API or a link to copy; lifecycle state Invited replaces any "can sign in" flag. |
| M03 | Account settings (change own password, theme) | Carried over | Me | One settings screen for the signed-in person; opens on its first visible section. |
| M04 | Account kinds and the compensation permission | Carried over, reshaped | Organization | Set a person's account kind (Employee or Admin) and grant the compensation permission. |
| M05 | Password reset issued by an Admin | Replaced | Organization | An Admin issues a reset link (emailed or shown to copy); an Admin never types a password (D16). |
| M06 | First-run setup | New | public | Setup page that exists only while no non-demo Organization exists and the demo is disabled; protected by the setup code (`Tenure__Setup__Code`, or generated and printed once in the API log); creates the Organization and its first Admin. See `08-self-hosting.md`. |
| M07 | Landing page, demo provisioning, demo bar, demo cleanup | New | public, all | See `09-demo.md`. |
| M08 | Organization settings | Carried over | Organization | One screen (name, logo, time zone, currency, employee-number prefix). |
| M09 | About page and board members | Carried over | Me (read), Organization (edit) | Hero, mission, values, milestones, board members; invented content in the demo (D44). |
| M10 | Companies | Carried over | Organization | Legal entities with an optional parent company. Comments on a company record are part of M33. |
| M11 | Departments | Carried over | Organization | Belong to the Organization, shared by its companies (D27). |
| M12 | Org chart and reporting lines | Carried over | Me (read), Organization (edit lines) | Tree view, lazy-loaded, plus a nested list view for phones and assistive technology. |
| M13 | People: directory, profile, add, edit, lifecycle | Carried over | Me (directory cards), Organization (everything else) | Directory card for everyone; private details only to self and Admins; lifecycle of section 3.7 replaces "deactivate" and "delete". |
| M14 | Employee import | Carried over | Organization | Template download, `.xlsx` upload only (D68), preview, all-or-nothing import, parsed on the server, matched by employee number, no automatic invitation. |
| M15 | My attendance: check-in, check-out, day timeline, monthly summary | Completed | Me | Built, with a "My attendance" navigation entry and a check-in card on the employee home. |
| M16 | Attendance management and "mark full day" | Carried over | Organization | Admin tool, every change audited. |
| M17 | Attendance corrections | Carried over | Me, My team, Organization | An approved correction replaces the original check-ins (D36). |
| M18 | Shifts and shift assignments | Carried over | Organization | One shift at a time; weekend per shift; "Shortfall allowance" (D37). |
| M19 | Holiday sets | Carried over | Organization | Named sets of dated holidays with one pay multiplier per set. |
| M20 | Leave policies and balances | Carried over | Organization, Me (own balances) | Calendar leave year, proportional grant, yearly reset with carry-forward (D39). |
| M21 | Leave requests | Completed | Me, My team, Organization | Adds cancellation, balance and overlap checks, working-day counting on the server and half days (D30, D40). |
| M22 | Compensation | Carried over, renamed | Organization (compensation permission), Me (own) | Salary components and each person's pay structure. Never called "payroll". |
| M23 | Payslip preview | New | Me (own), Organization (compensation permission) | Read-only preview for the current month computed from the pay structure: earnings, deductions, net. Printable. |
| M24 | Loans and loan types | Carried over | Me, Organization | Status-only sequence Waiting → Approved → Paid out → Completed, or Rejected (D35). |
| M25 | Expenses: categories, requests, approval, payment | Carried over | Me, My team, Organization | Waiting → Approved → Paid, or Waiting → Rejected. |
| M26 | Expense summary | Carried over | Organization | Totals by category, status and period. |
| M27 | Assets | Carried over | Organization, Me (My assets, own profile) | Categories, types, list, assign and return, summary; status follows the holder. |
| M28 | Employee documents | Carried over | Me, Organization | Document types in folders with custom fields, verification once, computed expiry; one list with status tabs; deletion per D67. |
| M29 | Organization documents | Carried over | Me (read), Organization (manage) | Folders of company-wide files. |
| M30 | Hiring: candidates and preboarding | Carried over | Organization | Candidate list and detail. |
| M31 | Hiring: job offers and "Hire" | Completed | Organization | Answer recorded once, only on a released and still valid offer; "Hire" creates the employee from the accepted offer. Offers live on the candidate; there is no separate offers list. |
| M32 | Hiring: candidate tasks | Completed | Organization, Me (feedback requests) | A task list on each candidate; an optional feedback provider (any employee) records status and feedback on their own task (D63). |
| M33 | Comments on company and employee records | Carried over | Organization | Stored in their own table, never in the audit trail (D46). |
| M34 | Exits | Completed | Me (resignation), Organization | Approval sets the end date (End employment); resignation withdrawable while waiting; one list with status tabs. |
| M35 | Announcements | Carried over | Me (read, comment, like, mention), Organization (post) | Only Admins post (D42). |
| M36 | Praise | Carried over | Me | Never to oneself; visible to everyone; removable by giver or Admin. |
| M37 | Notifications | Completed | all | Paged list, unread count, mark one read, mark all read, typed link targets. |
| M38 | Employee home | New | Me | The landing screen for Employees; birthdays and work anniversaries for everyone (D66). |
| M39 | My team | New | My team | Approvals, who is away, team calendar, team attendance (read-only), direct reports. |
| M40 | Organization dashboard | Carried over | Organization | The landing screen for Admins; includes the sign-in activity card. |
| M41 | Audit trail | Carried over | Organization | Read-only history of changes and approvals. |
| M42 | Command search | Carried over | all | Pages and people; reads the navigation registry. |
| M43 | Theme (light and dark) | Carried over | all | One two-way toggle; first visit follows the device (D47). |
| M44 | Application shell: sidebar, sidebar header, app header, breadcrumbs | Carried over | all | The sidebar header shows the Organization's name and the "Tenure" wordmark. |
| M45 | Export of lists | Replaced | Organization | CSV and Excel produced by the API; print layout instead of PDF (D45). |
| M46 | File uploads | Replaced | all | Files go through the API to disk storage; in the demo, a picker of built-in sample files (D22, D23). |
| M47 | Outgoing email | Replaced | none (API) | Sent by the API through optional SMTP; a link to copy without SMTP; never from the web app; never in a demo organization (D56). |
| M48 | Confirmation before destructive actions | Replaced | all | One confirmation dialog; type the record's name for irreversible deletes; no password prompt (D48). |
| M49 | Initial and demo data | Replaced | none | The demo seeder (`09-demo.md`) and first-run setup (M06) are the only sources of data. |
| M50 | Web app manifest and browser-tab icon | Carried over, reduced | public | A minimal manifest (name, colours, icons) and a "T" tile icon; no service worker. |

### 4.3 What each module does

**M01 Sign-in and password flows.** A person signs in with their work email and password, signs out from the user menu, and can request a reset link from the sign-in screen ("Forgot password?"). The reset link lets them choose a new password. After sign-in the person lands on their home screen (PROD-37). Sessions, lockout, token lifetimes and messages that do not reveal whether an email exists are in `04-security.md`.

**M02 Invitations and activation.** When an Admin adds a person, Tenure creates them in the Invited state and issues an invitation link that works once and expires. With SMTP configured the API emails it; without SMTP, and always in a demo organization, the Admin sees the link with a copy button. In a demo organization, completing the link is refused: the page explains that passwords are not set in the demo (D62). The Admin can resend it from the person's profile, which replaces the old link. Opening the link shows the activation screen, where the person chooses a password and becomes Active; they are then sent to sign-in ([04-security.md](04-security.md) SEC-24).

**M03 Account settings.** One screen for the signed-in person: change password (current and new password) and theme. The screen opens on the first section the person can see; a section with no visible content is not shown. Profile details are edited on the profile, not here. In a demo organization the password section says that passwords are not set in the demo (`09-demo.md`).

**M04 Account kinds and the compensation permission.** On a person's profile an Admin sets the account kind (Employee or Admin) and, if the Admin holds it, grants or revokes the compensation permission (section 3.6). The people list shows the account kind as a column and can filter by it. The last-Admin and last-holder protections apply.

**M05 Password reset issued by an Admin.** On a person's profile, "Send reset link" issues a reset link for an Active person: emailed when SMTP is configured, otherwise shown to copy. The Admin never sees, types or sets a password.

**M06 First-run setup.** While an installation has no non-demo Organization and the demo is disabled, `/` and every application route lead to the setup page. With the demo enabled the setup page is closed; a self-hoster who wants both completes setup first. The self-hoster enters the setup code (`Tenure__Setup__Code` from the environment, or generated and printed once in the API log), the Organization's name, time zone and currency, and the first Admin's name, email and password. After it succeeds the setup page no longer exists. Details in `08-self-hosting.md`.

**M07 Landing page and demo.** When the demo is enabled, `/` shows the landing page with "Try demo"; the visitor watches provisioning, picks one of three people and enters the app signed in; a demo bar switches between the three people. On a self-hosted installation `/` leads to sign-in (or to setup). The landing page's design is done later; its behaviour and the demo are in `09-demo.md`.

**M08 Organization settings.** One screen for the Organization's name and logo (an uploaded image, or a sample in the demo), time zone, currency and the employee-number prefix. Every supported currency uses two decimals (D68). The time zone and currency are chosen at setup and changing them later is governed by the rules in `02-rules/`. The Organization's name and logo appear in the sidebar header.

**M09 About page and board members.** A page every signed-in person can read: a hero image and headline, mission, values, a timeline of milestones, and the board members with photo, name and title. Admins edit it in place on the About page. The demo organization ships invented content.

**M10 Companies.** The Organization's legal entities. Each has a name, registration details, an optional parent company (no cycles), and its people. Every person belongs to exactly one company. A company with people cannot be deleted.

**M11 Departments.** Departments belong to the Organization and are shared by all its companies. A person belongs to at most one department. Admins create, rename and delete departments (refused while people belong to them) and assign people.

**M12 Org chart and reporting lines.** A tree of the reporting lines, starting from people who have no reporting manager, with picture, name and job title on each node. Everyone can view it; on phones and for screen readers it is shown as a nested list. Admins change reporting lines from the person's profile (cycle and self-reference refused).

**M13 People.** The directory lists every person whose employment has not ended (Invited and Active) as a card (name, job title, department, work email, picture) for anyone signed in. The profile has tabs: overview, employment, contact and emergency contact, attendance, leave, compensation (with the permission or for self), loans, expenses, documents, assets, comments (Admins) and history (Admins). A person edits only their own contact details, emergency contact and picture; an Admin edits the rest (D18). Admins add people on a full-page form (employee numbers are assigned by the system), and use the lifecycle actions of section 3.7. Health, blood group, family background and fingerprint fields do not exist.

**M14 Employee import.** An Admin downloads a template, fills it in, uploads it, and sees a preview with one line per row and every error found. Nothing is written until the Admin confirms, and then either every row is imported or none is. Rows are matched by employee number (existing numbers are updated, new numbers created; the counter continues above the highest). Imported people are Invited and receive no invitation until an Admin sends one. Only `.xlsx` files are accepted (D68), and parsing happens on the server.

**M15 My attendance.** The person's own attendance: a check-in and check-out control (time from the server's clock, no location), today's timeline, and a month view where each day carries its label (Present, Half day, Absent, Incomplete, Leave, Half-day leave, Holiday, Weekend; [attendance.md](02-rules/attendance.md) ATT-24) and hours. From a day the person can file an attendance correction. The screen has its own navigation entry, "My attendance", and the employee home carries the check-in card.

**M16 Attendance management.** Admins see everyone's attendance for a date range, paged by person, filter by company, department and person, and can "mark full day" for selected people on a day with a reason. Every change is audited.

**M17 Attendance corrections.** A person asks to change the check-in and check-out times of a day up to today, with a reason. Their manager or an Admin approves or rejects it. On approval the corrected times replace the original check-ins, and the removed times are kept in the approval's history entry.

**M18 Shifts.** A shift has working days (Monday to Friday by default), start and end times, a "Shortfall allowance" in minutes, a colour from the fixed set of eight, and its assigned people. A person has exactly one shift at a time; a new assignment ends the previous one the day before. A new person gets a shift on creation.

**M19 Holiday sets.** Named sets of public holidays, each holiday a name and a date, each set with a pay multiplier. Work on a holiday shows as "Holiday" with the hours and the multiplier.

**M20 Leave policies and balances.** A leave policy (leave type) has a name, a colour from the fixed set, paid or unpaid, an accrual and reset rule, a carry-forward number and an audience (who it applies to, evaluated live). Balances are kept per person and policy; Admins can adjust a balance with a reason. A person sees their own balances on the employee home and in "My leave".

**M21 Leave requests.** A person requests leave for a range of days, with full or half days (morning or afternoon). The server counts working days of the person's shift, skipping holidays and weekends, and refuses a paid request above the available balance or overlapping an existing request; waiting requests reserve balance. The manager or an Admin approves or rejects. The requester can cancel their own waiting request; an approver can cancel approved leave whose days are still in the future, which returns the days. A cancelled request is kept with the status Cancelled; approved leave is cancelled whole and filed again, never shortened (D68).

**M22 Compensation.** A catalogue of salary components (earnings and deductions, fixed or percentage) and, for each person, a pay structure: the components that apply and their amounts in the Organization's currency. Visible and editable only with the compensation permission; each person sees their own, read-only.

**M23 Payslip preview.** A read-only view of the current month's payslip computed from the person's pay structure: earnings, deductions and net, in the Organization's currency. Nothing is stored, issued or paid. A person sees their own under Me; a compensation-permission holder can open anyone's from Compensation. It has a print layout.

**M24 Loans.** A person requests a loan of a given type, amount and terms for themselves; nobody files one on someone else's behalf (D68). An Admin moves it through Waiting → Approved → Paid out → Completed, or rejects it. Amount and terms cannot change once approved, and an approved loan cannot be cancelled (D68). There is no repayment schedule. Admins manage loan types.

**M25 Expenses.** Admins define categories, each with an icon, a colour from the fixed set and optional custom fields. A person files an expense request for themselves (never on someone's behalf, D68) with one or more items and receipts. The manager or an Admin approves or rejects; an Admin marks it paid, and the paid date is recorded automatically. A request can be edited, or withdrawn (which deletes it), only while it is waiting.

**M26 Expense summary.** Admin totals of expense requests by category, status and month, as stat cards and a chart.

**M27 Assets.** Admins define categories and types and keep a list of assets with condition and status. Assigning an asset to a person and returning it is recorded in the asset's history. Marking a held asset Lost, Disposed or Under maintenance returns it automatically and names the holder in the history. A summary shows counts by status and condition. A person sees the assets they hold under My assets and on their profile.

**M28 Employee documents.** Admins define document types grouped in folders, with custom fields, an "expires" setting and whether a type is required. A person uploads their documents (or picks a sample in the demo). An Admin verifies or rejects each upload once; a rejection asks for a new upload. The system computes expiry and lists documents expiring within 30 days. The Admin view is one list with status tabs (waiting verification, verified, rejected, expiring within 30 days, expired, required outstanding; [documents.md](02-rules/documents.md) DOC-33). An Admin may delete any employee document; the person may delete their own while it is Waiting or Rejected; every deletion is audited (D67).

**M29 Organization documents.** Folders of company-wide files (policies, handbooks) that everyone can read and download and Admins manage.

**M30 Candidates.** Admins keep a list of candidates with their details, stage and the position they are hired for. A candidate's page holds their offer and their tasks.

**M31 Job offers and "Hire".** An Admin drafts an offer for a candidate, releases it, and records the candidate's answer once, only while the offer is released and still valid. An accepted offer shows "Hire", which creates the person (Invited, with company, department, job title, start date and pay from the offer) and links the candidate to them.

**M32 Candidate tasks.** A checklist on each candidate with name, start and end dates, an optional feedback provider and a status; Admins create, edit and delete tasks; the feedback provider (any employee) or an Admin sets status and feedback ([hiring.md](02-rules/hiring.md) HIRE-12, D63). A feedback provider sees their tasks under Feedback requests in the Me area and acts on those tasks only; the rest of hiring is Admin-only.

**M33 Comments on records.** Admins can leave comments on a company record and on a person's profile, with mentions. Comments are kept in their own table, separate from the audit trail, and can be edited by their author and deleted by their author or an Admin.

**M34 Exits.** A person files a resignation with a proposed last working day and can withdraw it while it waits (which deletes it); an Admin files a termination. An Admin approves or rejects. Approval performs "End employment" with that date and reason (section 3.7). The Admin view is one list with status tabs.

**M35 Announcements.** Admins post announcements to an audience (everyone, chosen companies, chosen departments or named people, evaluated live). Everyone in the audience reads them, likes them, comments with one level of replies and mentions people. The author edits; the author or any Admin deletes. Mentions and new announcements create notifications. No email is sent.

**M36 Praise.** Anyone signed in gives praise to another person with a badge and a message. Praise is visible to everyone, never given to oneself, and removable by the giver or an Admin. The Praise page lists all praise of the Organization, newest first ([announcements-and-praise.md](02-rules/announcements-and-praise.md)).

**M37 Notifications.** In-app notifications for events that concern the person (a request waiting for them, a decision on their request, a mention, an announcement). The bell in the sidebar footer shows an unread count and opens the latest items; the full list is the Notifications page; the list is paged; each item can be marked read and all can be marked read at once; clicking an item opens its target, which is stored as a typed reference (kind and id), not as a URL.

**M38 Employee home.** The landing screen for Employees and reachable by everyone as "Home": a check-in card, leave balances, the person's own waiting requests, upcoming holidays, the latest announcements, and this week's birthdays and work anniversaries, shown as day and month only, never the year or age (D66). If the person is a manager it also shows a My team card with the number of requests waiting for them and who is away today.

**M39 My team.** For managers only: an overview of direct reports with who is away today and this week, an approvals inbox of waiting leave, attendance corrections and expenses from direct reports, a team calendar by month showing their leave and holidays, and their attendance days, read-only.

**M40 Organization dashboard.** The landing screen for Admins: headcount and new joiners, attendance today, who is away, requests waiting for an Admin, documents expiring within 30 days, expense totals, and the sign-in activity card (sign-ins and absences per day over the last 7 days, [dashboard-and-activity.md](02-rules/dashboard-and-activity.md) DASH-16; there is only one sign-in method, so no per-method breakdown).

**M41 Audit trail.** A read-only, paged list of recorded changes and approvals (who, what, when, before and after), filterable by person, record kind and date. Nobody edits or deletes audit entries. What is audited is in `03-data-model.md`.

**M42 Command search.** A keyboard-opened search (Ctrl K or Cmd K, and the "Search" entry in the sidebar footer) over the pages the person may see and over people in the directory. It reads the same navigation registry as the sidebar, so it never offers a page the person cannot open.

**M43 Theme.** Light and dark, switched by one two-way sun-and-moon toggle in the sidebar footer and on the sign-in screens. On a first visit the theme follows the device; once toggled, the choice is remembered on that device. See `10-interface.md`.

**M44 Application shell.** The sidebar (collapsible to an icon rail on desktop, a sheet on phones), its header with the Organization's logo, name and the "Tenure" wordmark (it opens the About page), the sticky app header with the sidebar trigger and breadcrumbs, and the sidebar footer with search, notifications, theme toggle and the user menu (profile, account settings, sign out). In a demo organization the demo bar sits above the shell (`09-demo.md`).

**M45 Export of lists.** The people, companies and loans lists offer "Export" with a choice of CSV or Excel. The API produces the file from the current filters; the web app only downloads it. Any page prints cleanly through the print layout of `10-interface.md`; there is no PDF export.

**M46 File uploads.** Every upload (pictures, logos, receipts, documents, About images) goes to the API, which stores it through one storage interface on disk. In a demo organization the upload control is replaced by a picker of built-in sample files of the right kind (D22).

**M47 Outgoing email.** Invitations and password resets are the only emails; there is no exit email or any other (D68). The API sends them when SMTP is configured; otherwise the Admin gets the link to copy. A demo organization never sends email.

**M48 Confirmation.** Every destructive action goes through one confirmation dialog: irreversible deletes ask the person to type the record's name; other confirmations are a plain confirm. No password prompt.

**M49 Initial and demo data.** No data ships in the database. A self-hosted installation starts empty and is created by first-run setup; a demo organization is filled by the demo seeder with the Northstar Labs story (`09-demo.md`).

**M50 Web app manifest and tab icon.** A minimal manifest with the name "Tenure", theme colours and icons, and a browser-tab icon that is a tile with the letter "T" (`10-interface.md`). No service worker and no offline mode.

### 4.4 Requirements on module scope

**PROD-28.** Every module marked "Completed" in section 4.2 ships with every missing piece its notes name; a module that ships without one of them is not done.

**PROD-29.** No module, page, endpoint or setting for a feature listed in section 7 exists in the repository.

**PROD-30.** The words in the interface follow the glossary: "Organization", "End employment", "Compensation", "Attendance correction", "Shortfall allowance", "Payslip preview". The words "tenant", "payroll", "delete" (for a person), "regularization" and "superadmin" never appear in the interface.

## 5. Navigation

### 5.1 Principles

**PROD-31.** The sidebar, command search, breadcrumbs and page tabs read one navigation registry, `lib/routes.ts` of [05-architecture.md](05-architecture.md) section 6.8 (path, label, icon, area, and what the entry requires: signed in, manager, Admin or the compensation permission). Nothing hand-maintains a second list. This chapter gives the entries, their labels, their order and who sees them; 05 gives the complete page list and the folders.

**PROD-32.** Application URLs carry no Organization segment (D15). The paths below are the paths of the route table in [05-architecture.md](05-architecture.md) section 6.2; the route table there is authoritative; this list repeats only the paths a person navigates to.

**PROD-33.** There are exactly three areas (Me, My team, Organization). The sidebar shows them as four groups, in this order, each only for its audience: **Me**, **Company**, **My team**, **Organization**. "Me" and "Company" are two sidebar sections of the Me area (in the registry both have the area `me`); "Company" is a label, not an area. A group heading is not shown when the group would be empty.

### 5.2 Entries

**Public (signed out):**

| Path | Screen |
|---|---|
| `/` | Landing page when the demo is enabled; otherwise redirects to `/sign-in`, or to `/setup` while setup is open (M06) |
| `/sign-in` | Sign in |
| `/forgot-password` | Request a reset link |
| `/reset-password` | Choose a new password from a reset link |
| `/activate` | Choose a password from an invitation link |
| `/setup` | First-run setup (open only under the conditions of M06) |

Demo routes are listed in `09-demo.md`.

**Me group (anyone signed in):**

| Label | Path | Notes |
|---|---|---|
| Home | `/home` | Employee home (M38) |
| My attendance | `/attendance` | Check-in, timeline, month view, own corrections (M15, M17) |
| My leave | `/leave` | Balances and requests (M20, M21) |
| My expenses | `/expenses` | M25 |
| My loans | `/loans` | M24 |
| My pay | `/pay` | Own pay structure and payslip preview (M22, M23) |
| My assets | `/assets` | Assets the person holds (M27) |
| Documents | `/documents` | Tabs: My documents (M28), Company documents (M29) |
| Feedback requests | `/feedback-requests` | M32; shown only while `hasFeedbackRequests` is true (DASH-25's condition) |

**Company group (anyone signed in):**

| Label | Path | Notes |
|---|---|---|
| Announcements | `/announcements` | Admins see "New announcement" here (M35) |
| Praise | `/praise` | All praise of the Organization (M36) |
| Directory | `/people` | Directory cards; a card opens `/people/{id}` (M13) |
| Org chart | `/org-chart` | M12 |
| About | `/about` | M09; Admins edit in place |

**My team group (managers only):**

| Label | Path | Notes |
|---|---|---|
| Team | `/team` | Direct reports, who is away (M39) |
| Approvals | `/team/approvals` | Tabs: Leave, Attendance corrections, Expenses; each tab shows its waiting count |
| Team calendar | `/team/calendar` | M39 |
| Team attendance | `/team/attendance` | Direct reports' attendance days, read-only (M39) |

**Organization group (Admins only):**

| Label | Path | Sub-pages and tabs |
|---|---|---|
| Dashboard | `/admin/dashboard` | — |
| People | `/admin/employees` | Add `/admin/employees/new`; Import `/admin/employees/import`; a profile is `/people/{id}`, showing Admin sections to Admins |
| Companies | `/admin/companies` | One company `/admin/companies/{id}`; add and edit are full pages (`/admin/companies/new`, `/admin/companies/{id}/edit`) |
| Departments | `/admin/departments` | — |
| Attendance | `/admin/attendance` | Corrections `/admin/attendance/corrections` |
| Shifts | `/admin/shifts` | — |
| Holidays | `/admin/holidays` | Holiday sets |
| Leave | `/admin/leave` | Policies `/admin/leave/policies`; Balances `/admin/leave/balances` |
| Compensation | `/admin/compensation` | Only with the compensation permission. Salary components `/admin/compensation/components` |
| Loans | `/admin/loans` | Loans and loan types |
| Expenses | `/admin/expenses` | Summary `/admin/expenses/summary`; Categories `/admin/expenses/categories` |
| Assets | `/admin/assets` | One asset `/admin/assets/{id}`; Categories and types `/admin/assets/categories`; the summary is a tab of the list |
| Documents | `/admin/documents` | Document types `/admin/documents/types`; Organization documents `/admin/documents/organization` |
| Hiring | `/admin/hiring` | One candidate `/admin/hiring/{id}` with offer and tasks |
| Exits | `/admin/exits` | One list with status tabs; one exit `/admin/exits/{id}` |
| Audit trail | `/admin/activity` | — |
| Settings | `/admin/settings` | Organization settings (M08) |

**Sidebar footer (anyone signed in):** Search (opens command search), Notifications (the bell with unread count; "See all" opens `/notifications`), the theme toggle, and the user menu with "My profile" (`/people/{self}`), "Account settings" (`/settings`) and "Sign out".

**PROD-34.** Who sees which group:

| Person | Me group | Company group | My team | Organization |
|---|---|---|---|---|
| Employee without direct reports | yes | yes | no | no |
| Employee with direct reports | yes | yes | yes | no |
| Admin without direct reports | yes | yes | no | yes, Compensation only with the permission |
| Admin with direct reports | yes | yes | yes | yes, Compensation only with the permission |

In the demo the individual contributor is the first row, the team lead the second, and the HR Admin, who has direct reports and holds the permission, the fourth (D33).

**PROD-35.** A person's own profile is reached from the user menu and from the directory. On their own profile a person sees their private details and their own pay; on another person's profile, a non-Admin sees only the directory card fields.

**PROD-36.** The resignation action ("Resign") is on the person's own profile, on the employment tab, and opens the My resignation page `/exit` (file, follow, withdraw); neither is in the sidebar. Filing is not offered to someone who already has a waiting or approved exit.

### 5.3 Landing after sign-in

**PROD-37.** One function decides a person's home screen, and every redirect uses it (after sign-in, from `/` when signed in, from a sign-in screen when already signed in, and after switching people in the demo): an Admin lands on `/admin/dashboard`; everyone else on `/home`. Activation and a password reset do not sign the person in; they lead to sign-in ([04-security.md](04-security.md) SEC-24). No redirect goes to a page the person cannot see.

## 6. Cross-cutting product rules

**PROD-38.** Every list in the product is paged, sorted and searched on the server.

**PROD-39.** Dates and times are shown in the Organization's time zone, and money in the Organization's currency, through the shared formatting helpers of `10-interface.md`. There is one time zone and one currency per Organization (D40). Every supported currency has two decimals; currencies with zero or three decimals are not offered (D68).

**PROD-40.** Every approval, lifecycle action, account-kind change, permission change and Admin edit of another person's record writes an audit entry (`03-data-model.md` lists the audited records).

**PROD-41.** A demo organization behaves exactly like a self-hosted one except where `09-demo.md` says otherwise (no email, sample files instead of uploads, limits, lifetime).

## 7. Deliberately absent

Nothing in this table is built, stubbed or hidden behind a setting.

| Absent | Why |
|---|---|
| Google, Microsoft or any other external sign-in | Email and password only (D8). |
| SuperAdmin role, Manager role, custom roles, per-feature permission lists | Two account kinds and a derived manager (D19, D32). |
| Several organizations per person, an organization switcher, an organization segment in URLs | One Organization per person, taken from the session (D15). |
| Business units | Companies and departments cover the structure (D27). |
| Company spreadsheet import | An Organization has few companies; import stays for employees (D46). |
| Fingerprint identification and the fingerprint field | Biometric data with no hardware behind it (D18). |
| Health, blood-group and family-background fields | Not needed and sensitive (D18). |
| Browser geolocation, reverse geocoding, IP lookup at check-in | Check-in records time only (D17). |
| Creating or editing attendance records outside check-in, corrections and "mark full day" | No screen needs it; fewer ways to change attendance. |
| "Late" and "left early" labels | Not in the first release (D37). |
| A "superseded" flag on check-ins, a payable-hours figure | Replaced check-ins and holiday hours are shown as stated in D36 and D38. |
| A monthly leave reset | The leave year is the calendar year (D39). |
| Pay periods, pay runs, a "Payroll summary", stored payslips | Compensation shows structure and a preview only (D34). |
| A list of email addresses in configuration that may see salaries | Replaced by the compensation permission (D20). |
| Loan instalment schedules and repayment deductions | Loans are status-only (D35). |
| An Admin setting another person's password | Reset and invitation links only (D16). |
| A password prompt before deleting, and the endpoint that checked it | One confirmation dialog (D48). |
| Email to all staff when an announcement is posted, an exit email, any email other than invitations and resets; any email sent from the web app | In-app notifications; email only from the API (D56, D68). |
| Filing a loan or an expense on someone else's behalf; cancelling an approved loan; shortening approved leave | A loan is rejected before approval, approved leave is cancelled whole and filed again (D68). |
| Uploads from the browser to an outside image host; files in the database; an S3 adapter | Disk storage through the API (D23). |
| Uploads by demo visitors | Built-in sample files (D22). |
| PDF export and export libraries in the browser | Server CSV and Excel, print layout (D45). |
| The dashboard analytics page | It has no content worth building. |
| Tutorials page and videos | The docs and the demo take over. |
| Service worker, offline mode, install prompts | Caching private pages is a risk with no need behind it. |
| Third-party error telemetry and analytics in the app | Structured server logs instead (`05-architecture.md`). A public demo may count visits to its public pages in the operator's own Umami (`09-demo.md` DEMO-73). |
| A cache in front of people lists | Server paging makes it unnecessary, and a cache would serve stale data. |
| Decorative text effects (typing, scrambling, glowing cards) | Not part of the identity; the static title frame stays (D47). |
| Seed data in migrations or at start-up | First-run setup and the demo seeder (M06, M49). |
| A three-way theme switch | The two-way toggle stays (D47). |
| Generic soft delete or a recycle bin; deleting a person | D28. |
| Billing, plans, payments | G6. |
| A human-verification step before demo provisioning | D25. |
| Translations or an i18n library | English only, right-to-left ready (D5). |

## 8. Open points

None. The three points of the first draft (who grants the compensation permission, acting on one's own record, automatic approval of Admin-only requests) are settled by D60 and D61.
