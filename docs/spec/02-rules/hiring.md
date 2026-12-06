# Hiring

This chapter specifies candidates and preboarding, candidate tasks, job offers (draft, release, validity, recording the candidate's answer once) and "Hire", which creates the employee from an accepted offer. Implementers of the hiring screens and endpoints read it in full; the people implementer reads HIRE-40 to HIRE-45.

It relies on [cross-cutting.md](cross-cutting.md) for dates, money, lists, deletion, decisions and attachments, on [people.md](people.md) for creating an employee, and on [compensation-and-loans.md](compensation-and-loans.md) for who may see pay.

## What it is for

HR keeps track of people who are about to join: the candidate, the preboarding tasks that must be done before day one (paperwork, a technical exercise, a reference check), and the job offer. HR records the candidate's answer to the offer, and when the answer is yes, one action ("Hire") turns the candidate into an employee.

Out of scope, deliberately: job postings, applications, an applicant pipeline, interview scheduling, and a page or email through which the candidate answers the offer themselves. HR records the answer.

## Entities (in plain words; the schema is in [03-data-model.md](../03-data-model.md))

- **Candidate**: a person expected to join: name, email, mobile number, intended job title, intended department, and, once hired, the employee they became.
- **Candidate task**: a preboarding step for one candidate, optionally assigned to an employee who gives feedback on it.
- **Job offer**: at most one per candidate: the terms offered, its status and the facts of its release and answer.

## Candidates

| ID | Requirement |
|---|---|
| HIRE-01 | A candidate has a full name (1–200 characters), an email (a valid address, at most 254 characters), a mobile number (0–30 characters), an intended job title (1–100 characters) and an optional department of the organization. |
| HIRE-02 | Admins create, edit and delete candidates and manage their tasks and offers. Nobody else sees the candidate list. |
| HIRE-03 | A candidate's **stage** is never stored; it is derived when read, in this order: **Hired** when the candidate has become an employee; otherwise from the offer when one exists: `Draft` → **Offer in progress**, `Released` and today later than the validity date → **Offer expired**, `Released` → **Offer released**, `Accepted` → **Offer accepted**, `Rejected` → **Offer declined**; otherwise **Preboarding** when the candidate has at least one task; otherwise **Not started**. Because it is derived, adding or deleting a task or editing an offer can never leave a wrong stage behind. |
| HIRE-04 | "Start preboarding" is the action of adding the first task(s) to a candidate in stage Not started; it is not a separate stored step. |
| HIRE-05 | A hired candidate is read-only: nothing about the candidate, their tasks or their offer can be changed, and the candidate cannot be deleted. Any other candidate can be deleted; deleting removes their tasks and offer (with its files). |
| HIRE-06 | The candidate list is paged, searchable by name and email, filterable by stage and department, and sortable by name and last updated (default newest first). Filtering by stage uses the same derivation as HIRE-03, done in the query. |

## Candidate tasks

| ID | Requirement |
|---|---|
| HIRE-10 | A task has a name (1–200 characters), a description (0–2,000 characters), a start date and an end date (on or after the start date), an optional **feedback provider** (an employee whose employment has not ended), a status (`NotStarted`, `InProgress`, `Passed`, `Failed`; labels Not started, In progress, Passed, Failed) and feedback (0–2,000 characters). A new task is `NotStarted`. |
| HIRE-11 | Admins create, edit and delete tasks of candidates who are not hired. |
| HIRE-12 | The status and the feedback of a task can be changed by its feedback provider or by an Admin. Setting `Passed` or `Failed` requires feedback (1–2,000 characters). Any status may follow any other, so a mistaken result can be corrected while the candidate is not hired. |
| HIRE-13 | A feedback provider sees, in the Me area under "Feedback requests", the tasks assigned to them: the task, the candidate's name and intended job title, and nothing else about the candidate (no email, no phone, no offer). Assigning or changing the feedback provider notifies the new provider ([notifications.md](notifications.md)). |

## Job offers

| ID | Requirement |
|---|---|
| HIRE-20 | A candidate has at most one offer (unique per candidate). An offer has: job title (1–100 characters), company (required), department (optional), work type (`Permanent`, `Contract`, `Internship`), time type (`FullTime`, `PartTime`), joining date, offer validity date, an optional monthly basic salary (≥ 0, X-12, in the organization's currency, X-10), payment method (as in COMP-10) — these two only through HIRE-21's pay endpoint — and 0 to 5 contract files (X-60, X-61). |
| HIRE-21 | The offer's basic salary and payment method are pay. They are read and set only through `GET` and `PUT /api/v1/job-offers/{id}/pay`, open only to holders of the compensation permission (COMP-21); the offer's own requests and responses carry neither, so editing an offer never touches them. "Hire" copies them server-side into the new pay structure. |
| HIRE-22 | The offer statuses are `Draft`, `Released`, `Accepted` and `Rejected` (labels Draft, Released, Accepted, Declined). A new offer is `Draft`. Only a `Draft` offer can be edited. |
| HIRE-23 | **Release**: `Draft` → `Released`, by an Admin. Allowed only when the validity date is today or later and the joining date is on or after the validity date. Records the release instant and who released it. |
| HIRE-24 | A `Released` offer whose validity date is earlier than today is **expired**: this is derived when read, never stored. An expired offer cannot be answered. |
| HIRE-25 | **Record the answer**: `Released` → `Accepted` or `Rejected`, by an Admin, **once**, and only while the offer is not expired (today ≤ validity date). A decline may carry a reason (0–500 characters). Records the answer instant and who recorded it. It is a conditional update (X-43); a second attempt, or an attempt on a draft or expired offer, is refused with 409 `state_changed`. An answer, once recorded, can never be changed. |
| HIRE-26 | An offer can be deleted by an Admin in any status while the candidate is not hired. Deleting a declined or expired offer is how HR makes a new offer to the same candidate; deleting an accepted offer undoes the acceptance before hiring. |
| HIRE-27 | A released offer cannot be edited; to change its terms, delete it and create a new draft. |

### Offer state machine

| From | Action | To | Who | Condition |
|---|---|---|---|---|
| — | Create | `Draft` | Admin | Candidate not hired. |
| `Draft` | Edit | `Draft` | Admin | — |
| `Draft` | Release | `Released` | Admin | today ≤ validity date ≤ joining date |
| `Released` | Record answer: accepted | `Accepted` | Admin | today ≤ validity date; no answer yet |
| `Released` | Record answer: declined | `Rejected` | Admin | today ≤ validity date; no answer yet |
| any | Delete | (deleted) | Admin | Candidate not hired. |

`Released` past its validity date is shown as Expired and allows only Delete.

## Hire

| ID | Requirement |
|---|---|
| HIRE-40 | "Hire" is available only for a candidate whose offer is `Accepted` and who is not already hired. Only Admins hire. |
| HIRE-41 | "Hire" opens the same form as adding an employee ([people.md](people.md)), filled in from the candidate and the offer: full name, work email (the candidate's email, editable), mobile number, job title, company, department, joining date, work type and time type; and, for a holder of the compensation permission, the basic salary and payment method of the pay structure. The Admin completes whatever else adding an employee requires (for example reporting manager and shift) and confirms. |
| HIRE-42 | Confirming creates the employee by exactly the rules of adding an employee in [people.md](people.md) (system-assigned employee number, initial state, shift on creation, invitation rules, unique email within the Organization) and, in the same transaction, links the candidate to the new employee so that the candidate's stage becomes Hired. When the offer carries a basic salary, the new pay structure takes it, even when the Admin confirming does not hold the compensation permission (they never see it). |
| HIRE-43 | If any rule of adding an employee fails (for example the email already belongs to an account), nothing is saved: neither the employee nor the link. The error is shown on the form. |
| HIRE-44 | Two Admins pressing "Hire" for the same candidate at once produce one employee: the handler first locks the candidate row and re-reads it; the second request then finds the candidate hired and gets 409 `state_changed` with `currentStatus` `hired`. |
| HIRE-45 | Hiring writes an audit event on the candidate ("hired as employee <number>") in addition to the employee-creation event. |

## Edge cases

| Case | Expected result |
|---|---|
| Recording an answer for a draft offer | 409 `state_changed`: release it first. |
| Recording an answer the day after the validity date | 409 `state_changed`: the offer has expired. |
| Changing "accepted" to "declined" | Refused; answers are recorded once. Delete the offer and make a new one if the candidate changed their mind before hiring. |
| Releasing with a validity date in the past | Validation error on the validity date. |
| "Hire" for a candidate whose offer was declined | 409 `state_changed`. |
| A feedback provider tries to edit the task's dates | 403: only Admins edit tasks; the provider changes status and feedback. |
| Deleting the last task of a candidate with an offer | The stage stays derived from the offer. |

## What a demo visitor must see working

As the HR Admin: a candidate in preboarding with tasks in several statuses; a candidate with a released offer, recording the answer; a candidate with an accepted offer, pressing "Hire" and arriving on the new employee's profile; an expired offer shown as Expired. As the team lead: a "Feedback requests" entry for a candidate task, marking it Passed with feedback.
