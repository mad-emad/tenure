# Dashboard, home, My team and activity

This chapter specifies where each person lands after signing in, the Admin dashboard and how each of its numbers is computed, the employee home, the My team view, the sign-in activity card, and the read-only audit trail with what is recorded in it. Implementers of those pages and of the audit mechanism read it in full; every module implementer reads ACT-01 to ACT-06, because every command writes audit events.

It relies on [cross-cutting.md](cross-cutting.md) for dates (X-01 to X-08) and lists, and reads figures owned by other chapters: today's attendance state ([attendance.md](attendance.md)), leave balances and requests ([leave.md](leave.md)), holidays ([shifts-and-holidays.md](shifts-and-holidays.md)), the employee lifecycle and account states ([people.md](people.md)).

## Landing after sign-in

| ID | Requirement |
|---|---|
| DASH-01 | One function, `homeFor(person)`, decides the landing page, and every place that sends a signed-in person "home" uses it: after sign-in, after a demo persona switch, and when a signed-in person opens a sign-in page. (Accepting an invitation and resetting a password do not sign the person in; they lead to the sign-in page, [04-security.md](../04-security.md) SEC-24.) It returns the Admin dashboard (`/admin/dashboard`) for an Admin and the employee home (`/home`) for everyone else. |
| DASH-02 | No person is ever sent to a page their account kind cannot open. |

## Admin dashboard

The dashboard is the first page of the Organization area, for Admins only (anyone else gets the not-found page, PROD-10 in [01-product.md](../01-product.md); the API answers 403). Every figure is computed on the server in one request, in the organization's time zone. The two date windows share one named constant, `DashboardWindowDays = 14`, except birthdays and anniversaries, which use 7.

| ID | Requirement |
|---|---|
| DASH-10 | **Head count.** Over employees whose employment has not ended today: **Total**; **Registered** = those who have activated their account (access Active or Suspended); **Yet to register** = those still invited with an unexpired invitation link; **Not invited** = those still invited with no unexpired invitation link (never sent, expired or cancelled). Registered + Yet to register + Not invited = Total. |
| DASH-11 | **Waiting decisions.** Organization-wide counts of: leave requests `Waiting`, attendance corrections `Waiting`, expense requests `Waiting`, expense requests `Approved` awaiting payment, loans `Waiting`, employee documents `Waiting`, exit requests `Waiting`. Each count links to the matching filtered list. |
| DASH-12 | **New hires.** Employees whose joining date is within `DashboardWindowDays` of today (X-07: today − 14 to today + 14), sorted by joining date, each with name, job title, picture and joining date. |
| DASH-13 | **Leaving.** Employees whose end date (set by an approved exit or by "End employment") is within `DashboardWindowDays` of today, sorted by end date, each with name, job title, picture, end date and end reason. |
| DASH-14 | **Birthdays.** Build the list of the 15 calendar dates from today − 7 to today + 7. An employee whose employment has not ended and who has a birth date is listed when the month and day of their birth date equal the month and day of one of those dates; a birth date of 29 February matches 28 February in a year that is not a leap year (and 29 February in a leap year). Each entry shows the matching date from the list, sorted by it. Comparing month and day against an explicit list makes the window work across New Year. |
| DASH-15 | **Work anniversaries.** As DASH-14, using the joining date, and listing only when the matching date's year minus the joining year is at least 1 (a full year of service); the entry shows that number of years. |
| DASH-16 | **Sign-in activity.** For each of the 7 days from today − 6 to today, the number of successful sign-ins to the organization that day (organization-local date of the sign-in instant), and the 7-day total. A successful sign-in is recorded as a sign-in event (organization, employee, instant) when a password sign-in succeeds or when a demo visitor enters as, or switches to, a demo person. Sign-ins are counted, not distinct people. There is no breakdown by sign-in method. Beside it, for each past day of the 7, the number of people whose attendance status that day is Absent ([attendance rules](attendance.md)); today counts none, because its day is not over. Each day also says whether it was a day off: a Holiday or a Weekend, when that is the attendance status of more than half the people employed on it; the chart's tooltip names it beside the date ("Dec 10 (Holiday)"). |

**Worked example (DASH-14, DASH-15).** Today is 29 December 2026; the window is 22 December 2026 to 5 January 2027. A birthday on 3 January is listed on 3 January 2027. Someone who joined on 2 January 2026 is listed for a 1-year anniversary on 2 January 2027. Someone who joined on 20 December 2026 is not listed (0 years). In 2027 (not a leap year), with today 26 February 2027, a birth date of 29 February 2000 is listed on 28 February 2027.

## Employee home

The employee home is the first page of the Me area. Everyone has it, Admins included.

| ID | Requirement |
|---|---|
| DASH-20 | **Today.** The check-in card for the signed-in person: today's state, the check-in or check-out action and today's hours, as specified in [attendance.md](attendance.md). |
| DASH-21 | **Leave balances.** The person's available balance for each leave policy that applies to them, as computed in [leave.md](leave.md), with a link to request leave. |
| DASH-22 | **My requests.** The person's own items that are waiting: leave requests, attendance corrections, expense requests and loans in `Waiting`, a resignation in `Waiting`, and documents in `Waiting`; the latest 5, with a count and, when more than 5 wait, a link to each module's list. |
| DASH-23 | **Announcements.** The 3 newest announcements the person can see (ANN-04), with a link to the feed. |
| DASH-24 | **Upcoming holidays.** The next 3 holiday dates, from today on, of the holiday sets linked to the person's current shift ([shifts-and-holidays.md](shifts-and-holidays.md)), with each holiday's name. |
| DASH-25 | **Waiting for you** (only for a person with direct reports): the number of their direct reports' requests they can decide now, linking to My team. **Feedback requests** (only for a person who is the feedback provider of a candidate task not yet Passed or Failed): the number of such tasks, linking to the list (HIRE-13). |
| DASH-26 | **Celebrations.** Birthdays and work anniversaries of the organization's people, using the window and matching rules of DASH-14 and DASH-15, are shown on the employee home to anyone signed in. Each entry shows the person's name, picture and the occasion's day and month only ("Birthday · 3 Jan", "Work anniversary · 2 Jan"): never a year, an age or a number of years of service. The endpoint returns only those fields, so a birth year never leaves the server for this card. |

## My team

My team exists only for a person who has at least one direct report (someone whose reporting manager they are). "Team" always means **direct** reports whose employment has not ended; people who report to a direct report are not included. An Admin with direct reports sees My team for those direct reports only; their organization-wide view is the Organization area.

| ID | Requirement |
|---|---|
| DASH-30 | The My team entry in the navigation appears only for a person with at least one direct report, and its endpoints answer 403 to anyone else. |
| DASH-31 | **Team today.** One row per direct report: name, picture, job title, and today's label, chosen in this order: **Holiday** (today is a holiday of their shift); **On leave** (approved full-day leave today) or **Half-day leave, morning/afternoon** combined with their attendance for the other half; **Weekend**; **Checked in** (a check-in with no check-out after it), **Checked out** or **Incomplete**, as [attendance.md](attendance.md) defines; otherwise **Not checked in**. A person with an end date within the next 30 days also shows "Leaving on <date>". |
| DASH-32 | **Waiting for you.** The direct reports' leave requests, attendance corrections and expense requests in `Waiting`, oldest first, each opening the request with approve and reject (the rules are in each module's chapter). |
| DASH-33 | **Who is away.** The direct reports' approved leave days from today to today + 6, grouped by day, with the portion (full day, morning, afternoon). |
| DASH-34 | **Team calendar.** A month view (current month by default, navigable to other months) of the direct reports' approved leave, and their waiting leave shown distinctly as "requested", and the holidays of each report's shift ([shifts-and-holidays.md](shifts-and-holidays.md) SHF-35). Nothing else (no attendance, no pay) appears on it. |
| DASH-35 | A manager sees nothing about their direct reports beyond what this section and the module chapters grant them (no pay, no documents, no private details). |

## Audit trail

The audit trail is the organization's record of who changed what. It is written by the commands themselves and can only be read.

| ID | Requirement |
|---|---|
| ACT-01 | An audit event holds: the organization; the actor (the employee who acted, or none for "System"); the actor's name at that moment; the action (a lower-case dotted name, `<entity>.<verb>`, for example `expense-request.approved`, `asset.returned`, `employee.employment-ended`; `<entity>` is the entity type in kebab case, and only the actions this chapter names otherwise (`employee.activated`, `approval.auto-approved`, `compensation.updated`) differ from it); the entity type and ID; the entity's label at that moment (its name, title or number, so the event stays readable after the record is deleted); a list of changes `{ field, from, to }` for the fields allowed by ACT-05; an optional note (for example a rejection reason); and the instant. |
| ACT-02 | Audit events are written **explicitly** by the command that makes the change, in the same transaction (X-45), naming the action. There is no automatic, reflection-based diff in a save hook, and nothing skips writing because the request has no signed-in user. Timestamps and the organization column of every row are filled in by the persistence layer for every save, signed in or not ([05-architecture.md](../05-architecture.md)). |
| ACT-03 | Audit events are append-only: no endpoint updates or deletes one, and no code path issues an update or delete on them. They are removed only when their organization is removed. Record comments are not audit events; they live in their own table and are owned by [people.md](people.md) and [organization.md](organization.md). |
| ACT-04 | The actor is the person signed in who performed the action, even when the record belongs to someone else (an Admin editing an employee's attendance is the actor; the employee is the entity). In flows without a session (accepting an invitation, completing a password reset) the actor is the person the flow is for. First-run setup, the recovery command and automatic steps (automatic approval under X-47, written as `approval.auto-approved`; demo provisioning) have the actor "System". |
| ACT-05 | Sensitive values are never stored in an event. For these fields the event lists the field name with no `from` or `to` (stored as `{ "field" }` only): basic salary, payment method, every salary component amount and percentage, an offer's basic salary, a loan's amount, date of birth, gender, nationality, marital status, personal email, personal phone, home address and emergency contact. This is the one list of sensitive fields; [03-data-model.md](../03-data-model.md) DM-105 links to it. Sign-in identity columns (password hashes, security stamps) and token hashes are never named with values nor stored, and neither are passwords, tokens or invitation links; the action itself ("employee.password-reset-link-issued") says what happened. |
| ACT-06 | Every command that changes data writes at least one event. That includes every create, edit and delete in every module; every status change and decision (with the note or reason); lifecycle actions on people (invite, activate, suspend, restore, end employment, reactivate, cancel invitation); changes of account kind and of the compensation permission; settings changes; exports (X-55); and automatic steps. A list of each module's actions is kept in the API as one enum, so that a test can check that each command writes the action it declares. |
| ACT-07 | Only Admins read the audit trail. The Organization area has an audit trail page: paged newest first with a default page size of 50, filterable by entity type, action, actor and date range (organization-local dates of the instant), searchable by entity label. Each record page that Admins open (employee, company, department, asset, loan, expense request, exit request and the other records with their own page) has a "History" panel listing that record's events. A change to a pay structure or its component assignments is recorded on the employee, as `compensation.updated` (a pay structure has no ID of its own). Events whose action is `compensation.updated` or a grant or revocation of the compensation permission are returned only to holders of the compensation permission ([04-security.md](../04-security.md) SEC-84). |
| ACT-08 | Events are shown with the actor's name as stored, the action as a readable sentence ("Sara Ruiz approved expense request "Client visit, Lisbon""), the changes as "field: from → to" (or "field changed" for ACT-05 fields), and the instant in the organization's time zone. |

## Edge cases

| Case | Expected result |
|---|---|
| An Employee opens `/admin/dashboard` | The not-found page (PROD-10); the API answers 403; their home is `/home`. |
| A person with no direct reports opens My team | The not-found page; the API answers 403; the entry is not in their navigation. |
| Today is 2 January; a birthday on 30 December | Listed on 30 December (inside today − 7). |
| A sign-in at 23:30 local time, which is the next day in UTC | Counted on the local day. |
| An Admin changes a salary | Event `compensation.updated` lists "basic salary" with no values. |
| A person accepts their invitation | Event `employee.activated` with the person as actor. |
| A loan type is deleted | Event `loan-type.deleted` with its label; the trail still shows the name after the row is gone. |

## What a demo visitor must see working

As the HR Admin: landing on the dashboard with non-zero figures on every card (seeded dates are relative to the day of provisioning, so new hires, leavers, birthdays and anniversaries are always in the window), the sign-in card counting the visitor's own entries, the waiting-decision counts including the team lead's expense, and the audit trail showing the visitor's own actions a moment after they make them. As the team lead: the employee home with the "Waiting for you" card, and My team with the contributor's waiting leave, today's labels and the team calendar. As the contributor: the employee home with check-in, balances, their waiting leave, the latest announcements and the colleagues' birthdays and work anniversaries in the window (day and month only).
