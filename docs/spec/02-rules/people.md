# People

This chapter holds the business rules for the person record: its fields and who may see and change each of them, employee numbers, invitations and account activation, the employment lifecycle (Invited, Active, Ended) and its actions, suspending and restoring access, the directory card, employee import, and comments on person and company records. Read it if you build anything that creates, lists, shows or changes a person, and before any module that asks "is this person employed on this date" or "may this person sign in".

Related chapters: the access concept, the two account kinds and approval routing in [01-product.md](../01-product.md); passwords, invitation and reset tokens, sessions and their revocation, and who may grant roles and the compensation permission in [04-security.md](../04-security.md); companies, departments and the reporting line in [organization.md](organization.md); shift assignment on creation in [shifts-and-holidays.md](shifts-and-holidays.md); pay in [compensation-and-loans.md](compensation-and-loans.md); resignation and termination requests in [exits.md](exits.md); "Hire" from an accepted offer in [hiring.md](hiring.md); dates, deletion, audit, export and text rules in [cross-cutting.md](cross-cutting.md); the schema in [03-data-model.md](../03-data-model.md).

## What this module is for

Every person who works for the Organization has exactly one person record. It holds who they are, how to reach them, where they sit in the structure and the state of their employment and of their sign-in. A person is never deleted: employment is **ended**, the history stays, and the person can be **reactivated** if rehired. An Admin is also an employee, with their own record, leave and attendance.

Out of scope: health details, blood group, family background, health-insurance provider and any biometric (fingerprint) data, none of which exist anywhere in the system; an Admin setting or seeing anyone's password; permanent deletion of a person; a recycle bin; a separate "manager" role.

## Entities in plain words

- **Person** (called `Employee` in code): one row per person, with the field groups below, the account kind (`Employee` or `Admin`), the compensation-permission flag, and the lifecycle facts (activated at, end date, end reason, suspended).
- **Invitation**: a single-use link that lets an Invited person set their password and activate their account; it expires after 7 days.
- **Record comment**: an internal note written by an Admin on a person record or a company record, stored in its own table (not in the audit trail).
- **Import**: a spreadsheet of people checked as a whole, then applied in one transaction.

## Fields and who may see and change them

The person record has four levels of visibility. They are enforced by the API returning a different response shape per level, never by the frontend hiding fields ([04-security.md](../04-security.md)).

| Level | Fields | Read by |
|---|---|---|
| Directory card | full name, job title, department, work email, picture | anyone signed in |
| Private profile | everything in the card, plus employee number, company, reporting manager, joining date, work type, time type, notice period, work location, current shift, lifecycle state and end date, account kind, date of birth, gender, nationality, marital status, phone, personal email, address, emergency contact | self, Admin |
| Compensation | the pay structure | self, compensation permission ([compensation-and-loans.md](compensation-and-loans.md)) |
| Team facts | the person's leave, attendance and Waiting requests, as shown in My team | manager of the person, Admin (owned by [attendance.md](attendance.md), [leave.md](leave.md)) |

| ID | Requirement |
|---|---|
| PPL-01 | Each person has exactly one record, belongs to exactly one Organization (ORG-01) and exactly one company, and to at most one department ([organization.md](organization.md) ORG-21). |
| PPL-02 | The person record has these fields and limits (all text is trimmed and plain, X-80, X-81). **Card:** full name (required, 1–100); job title (0–100, free text); department (optional); work email (required, see PPL-05); picture (optional image attachment). **Employment:** employee number (system-assigned, PPL-10); company (required); reporting manager (optional, ORG-30 to ORG-32); joining date (required date); work type (`Permanent`, `Contract`, `Internship`; required, default `Permanent`); time type (`FullTime`, `PartTime`; required, default `FullTime`); notice period (`None`, `OneWeek`, `TwoWeeks`, `OneMonth`, `TwoMonths`, `ThreeMonths`; default `None`); work location (0–100, free text such as "Lisbon office"). **Personal:** date of birth (optional date, from 1900-01-01 to today); gender (optional: `Male`, `Female`, `Other`, `PreferNotToSay`; no default value); nationality (0–100); marital status (optional: `Single`, `Married`, `Divorced`, `Widowed`, `Other`). **Contact:** phone (0–30, digits, spaces and `+ - ( )` only); personal email (0–255, a valid address); address (0–200). **Emergency contact:** name (0–100), phone (0–30, as above), relationship (0–100). **Access:** account kind (`Employee` or `Admin`, default `Employee`); compensation permission (Admins only). |
| PPL-03 | **Self** may change only their own phone, personal email, address, the three emergency-contact fields and their picture, through an endpoint that accepts exactly those fields. Every other field is changed only by an **Admin**. A request that tries to set any other field through the self endpoint is refused by its shape (the field does not exist on it), not silently ignored. |
| PPL-04 | An Admin edits a person through endpoints that accept named fields (never a whole-entity copy). Each save writes one audit event listing only the fields whose value actually changed, with old and new values (X-45). Pay fields are never written to the audit event in clear; the event records that pay changed ([compensation-and-loans.md](compensation-and-loans.md)). |
| PPL-05 | The **work email** is the sign-in name. It is unique within the Organization, compared in a normalized form (trimmed, case-folded), enforced by the unique index on (Organization, normalized email) ([03-data-model.md](../03-data-model.md) DM-35): `Jane@Example.com` and `jane@example.com ` are the same address, both for sign-in and for uniqueness. A person whose employment has ended keeps their address, which is why a returning employee is reactivated (PPL-47), never created again. |
| PPL-06 | Changing the joining date is refused (422, `code` `joining_date_after_records`) when the person has check-ins, leave days or attendance corrections dated before the new joining date. The person's shift history is adjusted in the same transaction as [shifts-and-holidays.md](shifts-and-holidays.md) SHF-24 says. |

## Employee numbers

| ID | Requirement |
|---|---|
| PPL-10 | Every person has an **employee number**, unique within the Organization (unique index on Organization and number; a violation is 409 `conflict`). Numbers are compared trimmed and upper-cased. |
| PPL-11 | When a person is created (by the form, by "Hire", or by an import row without a number) the server allocates the number inside the creating transaction: it reads and increments the Organization's next employee number in one locked statement, and formats the number as the prefix followed by the counter padded with zeros to at least four digits. Two people created at the same moment therefore never receive the same number. |
| PPL-12 | A number is never reused (not after "Cancel invitation", not after the end of employment) and is never edited by anyone, through the interface, the API or an import. There is no upper limit: after `EMP-9999` comes `EMP-10000`. |
| PPL-13 | An import may bring existing numbers (PPL-53). After an import commits, the next employee number becomes the larger of its current value and (highest imported number that consists of the current prefix followed only by digits) + 1. Imported numbers of any other form are kept as they are and do not move the counter. |

Worked example. Prefix `EMP-`, next number 57. A new person receives `EMP-0057`; the counter becomes 58. An import brings `EMP-0120`, `EMP-0099` and `LEGACY-7`, and creates one row without a number. The row without a number receives `EMP-0058` during the import (counter 59); after commit the counter becomes max(59, 120 + 1) = 121, and `LEGACY-7` changes nothing. The prefix is then changed to `NS-`: the next person receives `NS-0121`.

## The employment lifecycle

A person's **lifecycle state** is derived, never stored as a free status, so that it can never contradict the facts it comes from. "Today" is the Organization's date (X-02).

| State | Condition | May sign in |
|---|---|---|
| **Invited** | the account has never been activated, and the employment has not ended | no (activates through an invitation link) |
| **Active** | the account has been activated, and the employment has not ended | yes, unless access is suspended |
| **Ended** | an end date is recorded and it is before today | no |

Employment "has not ended" means: no end date, or an end date on or after today. A person with a future end date is Active and is shown as "Leaving on <date>". **Access suspended** is a separate flag that only an Active person can carry; it blocks sign-in without changing employment. The end reasons are `Resigned`, `Terminated` and `Other`.

| ID | From | Action (exact label) | To | Who | What it does |
|---|---|---|---|---|---|
| PPL-40 | — | "Add person" | Invited | Admin | Creates the record, allocates the number (PPL-11), creates the first shift assignment from the joining date, writes the pay structure if given, and creates an invitation if "Send invitation now" is ticked (default ticked; in a demo organization the link is shown to copy, PPL-22). All in one transaction, after every part has been validated (PPL-30). |
| PPL-41 | Invited | "Send invitation" / "Resend invitation" | Invited | Admin | Issues a new invitation valid for 7 days and invalidates any earlier one (PPL-21). |
| PPL-42 | Invited | activation through the invitation link | Active | the invited person (not signed in) | Sets the password, records the activation instant, consumes the invitation (PPL-23). |
| PPL-43 | Invited | "Cancel invitation" | (record removed) | Admin | Allowed only when the person has no history (PPL-48). Really removes the record and its invitations, shift assignments, pay structure and record comments. Otherwise 409 (`code` `has_history`) with the message "This person already has records. End their employment instead." |
| PPL-44 | Invited or Active | "End employment" | Ended once the end date has passed | Admin; also set by an approved exit ([exits.md](exits.md)) | Records the end date, the reason and an optional note (PPL-80 to PPL-84). |
| PPL-45 | Active | "Suspend access" | Active, access suspended | Admin | Blocks sign-in and ends the person's sessions at once ([04-security.md](../04-security.md)). Refused for oneself ([cross-cutting.md](cross-cutting.md) X-48) and for the last Admin who can act (PPL-49). |
| PPL-46 | Active, access suspended | "Restore access" | Active | Admin | Allows sign-in again. |
| PPL-47 | Ended | "Reactivate" | Active (or Invited if the account was never activated) | Admin | Rehires the same person (PPL-85). |

The word "delete" is not used for people anywhere: not in the interface, the API routes, error messages or audit actions.

### End employment

| ID | Requirement |
|---|---|
| PPL-80 | "End employment" takes an end date (the last working day: not before the joining date and not more than 365 days after today), a reason (`Resigned`, `Terminated` or `Other`) and an optional note (0–500). An Admin cannot end their own employment ([cross-cutting.md](cross-cutting.md) X-48; their resignation goes through [exits.md](exits.md)). A past end date is allowed, to record a departure that already happened, but is refused (422, `code` `records_after_end_date`) while the person has check-ins dated after it. |
| PPL-81 | If the person has direct reports, the action lists them and offers to choose a new reporting manager (or "no manager") for each; the chosen changes are made in the same transaction, with an audit event each. Reassignment is optional and never blocks the action (the same applies to exit approval, [exits.md](exits.md) EXIT-24): a report left unassigned keeps the person as manager until the end date has passed, after which their requests go to the Admins ([organization.md](organization.md) ORG-34). |
| PPL-82 | From the day after the end date: the person cannot sign in and every session is refused on its next request ([04-security.md](../04-security.md)); no check-in, attendance correction or leave day can be dated after the end date; attendance shows nothing after it ([attendance.md](attendance.md)); leave grants stop at it ([leave.md](leave.md)); the person leaves the directory for non-Admins and the org chart. No scheduled job is needed: every rule compares the end date with today. |
| PPL-83 | Ending employment does not change the person's Waiting requests. Their approvers see "Employment ends on <date>" on each request and may still decide it; an Admin may still reject it after the end date. |
| PPL-84 | Changing a recorded end date (earlier, later, or clearing it while it is still in the future) is an Admin edit on the person with the same checks as PPL-80 and PPL-81. Clearing an end date that is already in the past is "Reactivate". |

### Reactivate

| ID | Requirement |
|---|---|
| PPL-85 | "Reactivate" is allowed only for an Ended person. It takes a new joining date (after the previous end date, not more than 365 days after today) and a shift for the first assignment from that date, and may change company, department, job title and reporting manager in the same form. It clears the end date, reason and note; keeps the employee number, the work email, the account and all history; and writes an audit event holding the previous joining date, end date and reason. The person becomes Active if their account was ever activated (their existing password works again; an Admin may issue a reset link, [04-security.md](../04-security.md)); otherwise they become Invited and an invitation is issued as in PPL-41. Reports and balances then start from the new joining date ([attendance.md](attendance.md) ATT-60, [leave.md](leave.md) LEAVE-24); the earlier period's records stay stored. |

### History, and the last Admin

| ID | Requirement |
|---|---|
| PPL-48 | A person **has history** when any of these exist for them: a check-in or attendance day, an attendance correction, a leave request or leave adjustment, an expense request, a loan, an asset ever assigned to them, an employee document, an exit request, praise given or received, an announcement, announcement comment or record comment they wrote, another person naming them as reporting manager, a candidate task naming them as feedback provider, or the candidate whose "Hire" created them. Their own shift assignments, pay structure, invitations and the record comments written about them are not history; they are removed with the record by "Cancel invitation". |
| PPL-49 | The Organization always keeps at least one **Admin who can act**: account kind Admin, activated, access not suspended, and no end date recorded. Every action that would leave zero such Admins is refused with 409 (`code` `last_admin`): changing the account kind to Employee, "Suspend access", "End employment", and the approval of an exit ([exits.md](exits.md)). The check runs inside the same transaction as the change. This is the one definition of an Admin who can act; PPL-86 and [04-security.md](../04-security.md) use it too. Nobody may suspend their own access or change their own account kind ([cross-cutting.md](cross-cutting.md) X-48). |
| PPL-86 | The compensation permission can be held only by an Admin; changing an Admin to Employee removes it in the same transaction. The first Admin of an Organization holds it from setup. Only a holder grants or revokes it, and only on another Admin, never on themself ([01-product.md](../01-product.md) PROD-20; [cross-cutting.md](cross-cutting.md) X-48). The Organization always keeps at least one holder who can act (PPL-49's definition): revoking it, changing a holder's account kind, suspending a holder's access and ending a holder's employment are refused (409, `code` `last_compensation_holder`) when they would leave none, so that pay can always be managed. |

## Creating a person

| ID | Requirement |
|---|---|
| PPL-30 | Only an **Admin** adds a person. Required: full name, work email, company, joining date (not more than 365 days after today) and a shift. Optional: every other field of PPL-02 except the employee number, and the pay structure. The API validates every part (person fields, the reporting line, the shift, the pay structure) before writing anything; then it writes the person, the number, the shift assignment, the pay rows and the invitation in one transaction. A failure in any part leaves nothing behind. |
| PPL-31 | "Hire" from an accepted offer ([hiring.md](hiring.md)) creates the person through the same use case, with the offer's values filled in. |

## Invitations and activation

| ID | Requirement |
|---|---|
| PPL-20 | Only an **Admin** issues invitations, from the person page, at creation (PPL-40) or for several Invited people at once from the list ("Invite selected"). An invitation can be issued only for an Invited person. |
| PPL-21 | An invitation is valid for 7 days from issue and can be used once. Issuing a new one invalidates every earlier one for that person, so at most one is valid at any time. "Cancel invitation" (PPL-43) removes the person, which invalidates it too. The token format, its storage and its single use are defined in [04-security.md](../04-security.md). |
| PPL-22 | The invitation is delivered by email through the API when SMTP is configured; otherwise the Admin is shown the link once, to copy, in the dialog that issued it ([08-self-hosting.md](../08-self-hosting.md)). A demo organization never sends email; the Admin is shown the link to copy ([04-security.md](../04-security.md) SEC-41), and opening it shows a page explaining that passwords are not set in the demo ([09-demo.md](../09-demo.md)). |
| PPL-23 | Opening a valid link shows the activation page with the person's name and Organization; setting a password that meets the password rules ([04-security.md](../04-security.md)) activates the account, records the instant, consumes the invitation and sends them to sign-in ([04-security.md](../04-security.md) SEC-24). An expired, used, replaced or unknown link shows one message, "This invitation link is no longer valid. Ask your administrator for a new one.", without saying which case applies. |
| PPL-24 | The person list shows, for each Invited person, the invitation state: "Not invited", "Invitation sent, expires <date>" or "Invitation expired". |
| PPL-25 | An Admin never sets or sees a password. For an Active person an Admin can issue a password-reset link, delivered like an invitation ([04-security.md](../04-security.md)). |

## The directory and profiles

| ID | Requirement |
|---|---|
| PPL-60 | The **directory** lists people whose employment has not ended (Invited and Active) as cards: full name, job title, department, work email, picture. **Anyone signed in** may open it. Search matches full name, job title and work email (X-22); filters: company, department; default sort full name ascending; paged on the server (X-20). |
| PPL-61 | The **people list** in the Organization area (Admin only) shows, per row: full name, employee number, job title, company, department, reporting manager, lifecycle state (with "Leaving on <date>" and "Access suspended" when they apply), account kind and invitation state. Filters: company, department, lifecycle state (default: Invited and Active; Ended is shown only when chosen), account kind. It exports to CSV and Excel (X-51); pay columns follow X-55. |
| PPL-62 | A person's **profile page** shows the private profile to **self** and **Admin**. Anyone else signed in sees the directory card, the person's place in the org chart and the praise they received ([announcements-and-praise.md](announcements-and-praise.md)). The manager of the person additionally reaches the person's leave and attendance from My team, not through the private profile. |
| PPL-63 | Responses that list people never include private-profile or compensation fields, whatever the caller's level; the private profile is a separate endpoint ([04-security.md](../04-security.md)). |

## Employee import

| ID | Requirement |
|---|---|
| PPL-50 | Only an **Admin** imports people. The file is an `.xlsx` workbook (no other format is accepted) of at most 2 MB and 1,000 data rows, uploaded to and parsed by the API; the browser never parses it. A downloadable template lists the columns of PPL-52 with one example row. In a demo organization the file is chosen from the built-in sample files (X-64). |
| PPL-51 | Import has two steps. **Preview:** the API parses the file and validates every row against the current data of the Organization and against the other rows of the file; it saves nothing and returns, per row, either "will create", "will update <employee number>" or the list of errors (column and message), plus totals. **Commit:** the Admin confirms; the API validates the same file again against the data as it is now; if any row has an error, nothing is saved and the errors are returned as field errors keyed by row and column (400 `validation_failed`); otherwise every row is applied in one transaction. The commit request sends the same file again (in a demo organization, the same sample key); nothing is kept between the two requests. |
| PPL-52 | Columns (header text exactly as in the template; `*` = required for a new person): Employee number; Full name*; Work email*; Company* (company name); Department (department name); Job title; Reporting manager (employee number or work email of an existing person or of another row in the file); Joining date* (`YYYY-MM-DD` or a spreadsheet date cell); Work type; Time type; Notice period; Work location; Shift* (shift name; used for new people only); Phone; Personal email; Address; Date of birth; Gender; Nationality; Marital status; Emergency contact name; Emergency contact phone; Emergency contact relationship. Enum columns accept the interface labels, case-insensitively. Unknown columns are an error for the whole file. Pay, account kind, lifecycle and the compensation permission are never imported. |
| PPL-53 | **Matching** is by employee number only, within the Organization. An empty number creates a new person with an allocated number. A number that matches nobody creates a new person with that number (1–20 characters: letters, digits, `-`, `_`). A number that matches a person updates that person. |
| PPL-54 | Row errors include: a required value missing; a value over its length limit or of the wrong type; a company, department or shift name that does not exist; a reporting manager that does not resolve, is the person themself, has ended employment, or forms a cycle in the final state of all rows (ORG-31); a work email that belongs to another person of the Organization (message: "This email is already in use"); the same employee number or work email on two rows (error on both); a matched person whose employment has ended ("Reactivate this person before updating them by import"). |
| PPL-55 | On an update, an empty optional cell leaves the field unchanged (an import never clears a value), and the Shift column is ignored with a warning (shift changes are made in shifts). A changed work email is applied (it must still be unique). |
| PPL-56 | People created by import are Invited with no invitation sent; the Admin invites them from the list (PPL-20). |
| PPL-57 | Commit writes one audit event per created or updated person (changed fields only) and one audit event for the import (file name, rows created, rows updated). The employee-number counter is moved as PPL-13 says, in the same transaction. |

Worked example. The Organization has `EMP-0001` Ana Silva (Active). A file has three rows: (1) `EMP-0001`, job title "Head of People" → will update `EMP-0001`, job title only; (2) no number, "Kofi Mensah", `kofi@northstar.example`, company "Northstar Labs Inc.", shift "Standard" → will create with the next allocated number; (3) `EMP-0200`, "Lena Weber", work email `ana.silva@northstar.example` (Ana's address) → error "This email is already in use". The preview shows 1 update, 1 create, 1 error; commit is refused until row 3 is fixed. After the fix, commit applies all three in one transaction and the counter becomes at least 201.

## Comments on person and company records

| ID | Requirement |
|---|---|
| PPL-70 | A person record and a company record ([organization.md](organization.md) ORG-15) carry **record comments**: internal notes written and read by **Admins** only. They are stored in their own table, separate from the audit trail, and never appear in the audit trail or in responses to non-Admins, including the person the comment is about. |
| PPL-71 | A comment is plain text of 1–2,000 characters (X-80, X-81) and may mention Admins only (X-83); mentioning anyone else is refused. A mention notifies the mentioned Admin ([notifications.md](notifications.md)). |
| PPL-72 | The author may edit their own comment; the edit time is shown. The author or any Admin may delete a comment (plain confirmation, X-33). |
| PPL-73 | Comments are listed newest first, 20 per page (X-25). |
| PPL-74 | Comments on a person are removed with the record only by "Cancel invitation" (PPL-43). Comments on a company are removed when the company is deleted. |

## Edge cases

| Case | Expected result |
|---|---|
| End employment with end date today. | The person stays Active and can sign in until the day ends in the Organization's time zone; tomorrow they are Ended. |
| End employment with an end date three weeks ahead, person has approved leave in week four. | Allowed. Leave days after the end date are outside employment: they cost nothing and attendance shows nothing for them ([leave.md](leave.md) LEAVE-24). |
| End employment back-dated to last Friday; the person checked in on Monday. | Refused with `records_after_end_date` naming Monday. |
| Two Admins; Admin A suspends Admin B, then B tries to suspend A from another session. | B's session ended when B was suspended, so B's request is refused as unauthenticated. If both requests race, the second transaction finds only one Admin who can act and is refused with `last_admin`. |
| The only Admin tries to change their own account kind to Employee. | Refused ([cross-cutting.md](cross-cutting.md) X-48, self-change code). |
| An Invited person with no history has "Cancel invitation", and their number was `EMP-0042`. | The record is removed. The next person receives `EMP-0043` or later, never `EMP-0042`. |
| An Invited person for whom an Admin already recorded attendance. | "Cancel invitation" is refused (`has_history`); "End employment" is offered. |
| Reactivation of someone whose previous end date was 2025-06-30, new joining date 2026-03-01. | Allowed. Attendance reports and leave balances start on 2026-03-01; the 2025 records stay in the database and in the audit trail. |
| Import row matches `emp-0001 ` (lower case, trailing space). | Matches `EMP-0001` (numbers are compared trimmed and upper-cased). |
| A person changes their own personal email to a value already used as someone's work email. | Allowed: only the work email must be unique. |
| Self tries to change their job title. | Not possible: the self endpoint has no such field. |

## What a demo visitor must see working

- As the HR Admin: the people list showing every lifecycle state (Invited people marked "Not invited", Active people, at least one Active person "Leaving on" a future date, and Ended people when that filter is chosen); a private profile; editing a person and finding only the changed fields in the audit trail; "Suspend access" and "Restore access" on someone; "End employment" on a person with direct reports, which asks for their reassignment; "Reactivate" on an Ended person; the self-change refusal when trying to suspend themself or change their own account kind ([cross-cutting.md](cross-cutting.md) X-48); an import preview from a built-in sample file showing creates, updates and errors, then its commit; record comments on a person and on a company. In a demo organization the invitation dialog shows the link to copy; opening it explains that passwords are not set in the demo.
- As the team lead and the contributor: the directory with cards only; their own private profile; editing their own phone and emergency contact; no access to anyone else's private profile.

## Open points

- None. "End employment" from Invited (PPL-44) is confirmed by D69.
