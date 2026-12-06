# Exits

This chapter specifies how employment ends through a request: resignations and terminations, their approval, the last working day and what happens on and after it, withdrawal, and the assets and open items to recover. Implementers of the exit screens and endpoints read it in full; the people, attendance, shift and security implementers read EXIT-20 to EXIT-27.

It relies on [cross-cutting.md](cross-cutting.md) for dates, lists, decisions and attachments; on [people.md](people.md) for the employment lifecycle ("End employment", "Reactivate"); on [shifts-and-holidays.md](shifts-and-holidays.md) for shift assignments; on [assets.md](assets.md) for held assets; and on [04-security.md](../04-security.md) for refusing sign-in.

## What it is for

An employee resigns, or an Admin proposes a termination; an Admin approves it. Approval fixes the person's last working day. Until that day the person works normally and is shown as "in exit process"; from the next day they can no longer sign in, leave the directory, and are shown in Admin lists with the "Ended" label and their end reason (for example "Ended · Resigned"). Admins see what the person still holds so that it can be recovered.

Out of scope, deliberately: email about exits (requests and decisions are notified in the application only), notice-period calculation, final settlement, exit interviews, offboarding checklists, and a scheduled job that "processes" exits (everything follows from the stored end date, so there is nothing to run and nothing to miss).

## Entities (in plain words; the schema is in [03-data-model.md](../03-data-model.md))

- **Exit request**: the employee who leaves, the kind (`Resignation` or `Termination`), the proposed last working day, the reason, for a termination whether it was discussed with the employee, 0 to 5 files, the status, who filed it, who decided it and when, and a decision note or rejection reason.
- The **employee record** holds the end date and the end reason (Resigned, Terminated, Other); [people.md](people.md) owns those fields.

## Filing

| ID | Requirement |
|---|---|
| EXIT-01 | A **resignation** is filed by the employee for themselves (self) and by nobody else. Any employee, Admins included, may resign. |
| EXIT-02 | A **termination** is filed by an Admin for another employee, never for themselves. |
| EXIT-03 | A request carries: the last working day (a calendar date from today to today + 365 days, X-02, and on or after the employee's joining date); a reason (1–2,000 characters); for a termination, "discussed with the employee" (yes or no, required); 0 to 5 files (X-60, X-61). |
| EXIT-04 | An employee can have at most one `Waiting` exit request (a partial unique index). A request is also refused when the employee's employment has already ended, or when they already have an end date set (by an approved exit or by "End employment"). |
| EXIT-05 | While a request is `Waiting`, the person who filed it may edit the last working day, the reason, the "discussed" flag and the files, or withdraw it (X-41). The kind and the employee cannot change. Editing never changes the status. |

## Deciding

| ID | Requirement |
|---|---|
| EXIT-10 | Exit requests are decided by **Admins only**, never by a manager, and never by the person who filed the request or the employee who is leaving (X-42). When no one is an eligible decider, the request is approved automatically under X-47. |
| EXIT-15 | The organization's last Admin who can act, and the last holder of the compensation permission, cannot resign: their resignation is refused at filing (409, `last_admin` or `last_compensation_holder`) with "Make another person an Admin before resigning" or "Give another Admin the compensation permission before resigning", because neither may be removed ([people.md](people.md), [compensation-and-loans.md](compensation-and-loans.md) COMP-24). The same checks run again at approval, also for a termination. |
| EXIT-11 | **Approve**: `Waiting` → `Approved`, with an optional note (0–2,000 characters). Allowed only while the last working day is today or later; when the date has passed while the request waited, approval is refused (422 `last_day_passed`, "The last working day has passed. Edit the date first.") so that nobody's employment ends in the past by accident. |
| EXIT-12 | **Reject**: `Waiting` → `Rejected`, with a required reason (1–2,000 characters). Final. Nothing changes on the employee. |
| EXIT-13 | Approve and reject are their own endpoints and conditional updates (X-43). The edit endpoint never changes the status. There is no generic status update. |
| EXIT-14 | `Approved` and `Rejected` are final for the request. After approval, a change of plan (a different last day, the person stays) is made on the employee with "End employment" or "Reactivate" ([people.md](people.md)), not on the request. |

### State machine

| From | Action | To | Who | Effect |
|---|---|---|---|---|
| — | Resign | `Waiting` | self | Admins notified. |
| — | Propose termination | `Waiting` | Admin, for another employee | Other Admins notified. |
| — | (no eligible decider, X-47) | `Approved` | System | As Approve. |
| `Waiting` | Edit | `Waiting` | the filer | Date, reason, flag, files change. |
| `Waiting` | Withdraw | (deleted) | the filer | X-41. |
| `Waiting` | Approve | `Approved` (final) | Admin, not the filer or the leaver; last working day ≥ today | EXIT-20 applies. |
| `Waiting` | Reject | `Rejected` (final) | Admin, not the filer or the leaver | Reason required. |

Interface labels: Waiting, Approved, Rejected.

## What approval does

| ID | Requirement |
|---|---|
| EXIT-20 | In the same transaction as the approval, the employee's end date is set to the last working day and the end reason to `Resigned` (resignation) or `Terminated` (termination), using the same operation as "End employment" in [people.md](people.md). |
| EXIT-21 | Up to and including the last working day the person is employed as before: they sign in, check in, request leave and appear in the directory. The interface labels them "Leaving on <date>". |
| EXIT-22 | From the day after the last working day (in the organization's time zone) the person's employment has ended: they cannot sign in, any session they hold is refused on its next request ([04-security.md](../04-security.md)), they leave the directory, and Admin lists show them with the "Ended" label and their end reason (for example "Ended · Resigned"). This is computed from the end date and today; no job runs at midnight. |
| EXIT-23 | Also in the approval transaction, the person's shift changes dated after the last working day are deleted by `IEmployeeDirectory.EndEmploymentAsync` ([shifts-and-holidays.md](shifts-and-holidays.md) SHF-27); the change in force on that day stops applying after it. |
| EXIT-24 | Approval never blocks on open items. The approval screen and the request show, for information: the assets the person holds ([assets.md](assets.md)), their `Waiting` leave, correction and expense requests, their approved leave after the last working day, their loans that are `Approved` or `PaidOut`, and their direct reports. |
| EXIT-25 | Leave cannot be requested or approved for days after a person's end date ([leave.md](leave.md)); attendance is not expected after it ([attendance.md](attendance.md)). |
| EXIT-26 | From the day after the last working day, a person whose reporting manager's employment has ended is treated as having no manager: their requests go to the Admins ([01-product.md](../01-product.md)). The approval screen lists the leaver's direct reports so that an Admin can assign them a new manager. |
| EXIT-27 | Assets still held by the person after the last working day stay `Assigned` to them and appear under the asset list filter "held by someone whose employment has ended" until an Admin returns them ([assets.md](assets.md), AST-41). |

**Worked example.** Today is 6 December 2026. An employee resigns with last working day 31 December 2026; an Admin approves on 8 December. The end date becomes 31 December and the reason Resigned. The employee works and signs in normally through 31 December (shown "Leaving on 31 Dec 2026"); on 1 January 2027 (organization time) sign-in is refused and the person leaves the directory; Admin lists show "Ended · Resigned". Any shift change dated after 31 December was deleted at approval. The laptop they still hold on 1 January appears in the "to recover" filter.

## Who sees what, and the list

| ID | Requirement |
|---|---|
| EXIT-30 | Self sees their own resignation requests in every status. An employee never sees a termination request about them while it is `Waiting` or after it is `Rejected`; once one is approved, they see their last working day on their own profile, not the request. |
| EXIT-31 | Admins see every exit request. Managers see no exit requests; in My team, an approved leaver shows "Leaving on <date>". |
| EXIT-32 | The Admin exit list is one paged list with tabs computed on the server: **Waiting**; **In exit process** (`Approved`, last working day ≥ today); **Exited** (`Approved`, last working day < today); **Rejected**. Searchable by employee name and number, filterable by kind, company and department, sortable by last working day (default ascending in Waiting and In exit process, descending in Exited) and submitted date. |
| EXIT-33 | Notifications ([notifications.md](notifications.md)): a new `Waiting` request notifies every Admin except the filer; a decision notifies the filer, and for a resignation also the employee (who is the filer). A termination's approval does not notify the leaving employee. |

## Edge cases

| Case | Expected result |
|---|---|
| An employee files a termination | 403: terminations are filed by Admins. |
| An Admin files a resignation for someone else | 403: resignations are filed by the person themselves. |
| A second request while one is waiting | 409 `conflict`. |
| Last working day before today at filing | Validation error on the date. |
| Approval after the last working day has passed | 422; the filer edits the date, then it can be approved. |
| The only Admin resigns | Refused (EXIT-15). |
| The only Admin proposes a termination | Approved automatically under X-47 (EXIT-10). |
| The resignation is withdrawn after approval | Not possible (EXIT-14); an Admin uses "Reactivate" or changes the end date on the employee. |
| Two Admins decide at once | One succeeds; the other gets 409 `state_changed`. |

## What a demo visitor must see working

As the HR Admin: the exit list with one request in each tab (a waiting resignation, a person in exit process, a person who has left, a rejected request), approving the waiting one and seeing the person become "Leaving on <date>" with their assets listed, and the "to recover" asset filter. As the contributor: filing a resignation, editing it and withdrawing it.
