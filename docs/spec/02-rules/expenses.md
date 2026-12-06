# Expenses

This chapter specifies expense reimbursement: categories with custom fields, requests made of items, the state machine, approval by the person's manager or an Admin, marking a request paid, and the expense summary. Implementers of the expense screens and endpoints read it in full.

It relies on [cross-cutting.md](cross-cutting.md) (money X-10 to X-15, lists X-20 to X-25, deletion X-30 to X-34, decisions X-40 to X-45, attachments X-60 to X-64, custom fields X-70 to X-72, text X-80 to X-83) and on the approval routing table in [01-product.md](../01-product.md).

## What it is for

An employee who paid for something on the organization's behalf files an expense request listing what they spent. Their manager or an Admin approves or rejects it; an Admin then marks it paid when the money has been reimbursed. Admins see a summary of what was spent and paid.

Out of scope, deliberately: drafts (a request is submitted when it is saved), a "receipt required" setting, spending limits, per-request currencies, mileage or per-diem calculations, and reimbursement through pay.

## Entities (in plain words; the schema is in [03-data-model.md](../03-data-model.md))

- **Expense category**: a kind of spending defined by the organization ("Travel", "Meals"), with an icon, a colour and its own custom fields.
- **Expense request**: one person's claim: a title, a status, one or more items, who decided it and when, an optional decision note or rejection reason, and the instant it was paid.
- **Expense item**: one thing paid for: title, date, amount, category, optional bill number and details, values for the category's custom fields, and receipt files.

## Categories

| ID | Requirement |
|---|---|
| EXP-01 | A category has a title (1–100 characters, unique in the organization per X-82), a description (0–500 characters), an icon chosen from the application's fixed icon set, and a colour chosen from the fixed set of eight user-selectable colours ([10-interface.md](../10-interface.md)). |
| EXP-02 | A category has 0 to 20 custom fields that follow X-70 to X-72. |
| EXP-03 | Admins create, edit and delete categories and their fields. Anyone signed in may read categories and their field definitions (to fill in a request). |
| EXP-04 | A category cannot be deleted while any expense item refers to it (X-32). |

## Requests and items

| ID | Requirement |
|---|---|
| EXP-10 | A person files an expense request for themselves only (self). Nobody files on another person's behalf, so the person a request belongs to is always the person who filed it. |
| EXP-11 | A request has a title (1–200 characters) and 1 to 50 items. It is created in status `Waiting` (or approved automatically under X-47). |
| EXP-12 | An item has a title (1–200 characters), a date (a calendar date no later than today, X-02), an amount (> 0, X-12), a category (must exist in the organization), a bill number (0–50 characters), details (0–500 characters), values for the category's custom fields (validated per X-71 against the definitions loaded from the database), and 0 to 5 receipt files (X-60, X-61). |
| EXP-13 | The request total is the sum of its item amounts. It is computed when read and never stored or typed. |
| EXP-14 | While a request is `Waiting`, its owner may edit it: change the title, add, change and remove items (at least one must remain). An item ID in the edit that does not belong to this request is a validation error (400), never a server error. Editing does not change who must decide it. |
| EXP-15 | While a request is `Waiting`, its owner may withdraw it (X-41): the request, its items, their field values and their receipt files are deleted. |
| EXP-16 | Once a request has left `Waiting`, nobody can edit, withdraw or delete it. |

## Decisions and payment

| ID | Requirement |
|---|---|
| EXP-20 | A `Waiting` request is decided by the **manager of the person** (their direct reporting manager) or by **any Admin**, never by the person themselves (X-42). |
| EXP-21 | `Waiting` → `Approved` ("Approve"), with an optional note (0–500 characters). Records who decided and when. |
| EXP-22 | `Waiting` → `Rejected` ("Reject"), with a required reason (1–500 characters). Records who decided and when. Final. |
| EXP-23 | `Approved` → `Paid` ("Mark paid"): **Admins only**, never the person the request belongs to (X-48; when no other Admin is eligible, X-47 applies). The paid instant is set by the server at that moment; it is never typed, and nothing clears it afterwards. The "paid on" date shown is its organization-local date (X-06). Final. |
| EXP-24 | When no one other than the person filing is an eligible decider for a step (approval, or marking paid), that step is taken automatically under X-47. |
| EXP-25 | Every decision and "Mark paid" is its own endpoint and a conditional update (X-43). There is no general "change status" endpoint, and the edit endpoint never changes the status. |
| EXP-26 | Notifications ([notifications.md](notifications.md)): a new `Waiting` request notifies its approvers as NTF-07 defines (the person's manager, or every Admin when the person has no manager or the manager is ended or suspended); approval and rejection notify the owner; "Mark paid" notifies the owner. Each notification goes to the person the request belongs to, never to whoever happened to perform an earlier step. |

### State machine

| From | Action | To | Who | Effect |
|---|---|---|---|---|
| — | File | `Waiting` (or `Approved` under X-47) | self | Approvers notified. |
| `Waiting` | Edit | `Waiting` | self | Title and items change. |
| `Waiting` | Withdraw | (deleted) | self | X-41. |
| `Waiting` | Approve | `Approved` | manager of the person, or Admin; not self | Owner notified. |
| `Waiting` | Reject | `Rejected` | manager of the person, or Admin; not self | Reason required; owner notified. Final. |
| `Approved` | Mark paid | `Paid` | Admin; not self (X-47 when no other Admin is eligible) | Paid instant set by the server; owner notified. Final. |

Interface labels: Waiting, Approved, Rejected, Paid.

## Who sees what

| ID | Requirement |
|---|---|
| EXP-30 | Self sees their own requests in the Me area, in every status. |
| EXP-31 | A manager sees the requests of their direct reports in the My team area, in every status, and can decide the `Waiting` ones. They do not see requests of people who report to their reports. |
| EXP-32 | Admins see every request in the Organization area. |
| EXP-33 | Every list is paged and searchable by title and (for team and organization lists) employee name; filterable by status, category (a request matches when any item has it), employee and submitted-date range; sortable by submitted date (default newest first), total and status. The organization list also filters "Approved, awaiting payment" (status `Approved`). |

## Summary

The expense summary is an Organization-area page for Admins, computed on the server for a chosen date range (default: the current calendar year, X-02).

| ID | Requirement |
|---|---|
| EXP-40 | **Paid requests**: the number of requests in status `Paid` whose paid date (X-06) is in the range. **Paid amount**: the sum of their totals. |
| EXP-41 | **Waiting requests**: the number of requests in status `Waiting` now, whatever the range (it is a to-do count, not a history). |
| EXP-42 | **Paid amount by category**: for the paid requests of EXP-40, the sum of item amounts grouped by item category, largest first. A request with items in two categories contributes each item to its own category. |
| EXP-43 | **Requests by status**: the number of requests submitted in the range (organization-local date of creation) grouped by current status. |
| EXP-44 | **Paid per month**: for each of the 12 calendar months ending with the month that contains the end of the range, the sum of totals of requests paid in that month. Months with nothing paid show 0.00. |
| EXP-45 | Every figure is in the organization's currency (X-10) and labelled with it; there is no fixed currency label anywhere. |

**Worked example.** Range 1 January to 31 December 2026. Request A (paid 10 March): items Travel 300.00 and Meals 45.50, total 345.50. Request B (paid 2 April): Travel 120.00. Request C: `Approved`, not paid, 80.00. Request D: `Waiting`, 60.00. Paid requests = 2; paid amount = 465.50; waiting = 1; by category: Travel 420.00, Meals 45.50; by status (all submitted in 2026): Paid 2, Approved 1, Waiting 1; per month: March 345.50, April 120.00, every other month 0.00.

## Edge cases

| Case | Expected result |
|---|---|
| A mandatory custom field is left empty | Validation error naming the field (X-71). |
| A `Number` field contains "12,5" | Validation error: use `.` as the decimal separator. |
| An item's date is tomorrow | Validation error "The expense date cannot be in the future." |
| An amount of 0 or 10.005 | Validation error on the amount (X-12). |
| The manager and an Admin decide at the same moment | One succeeds; the other gets 409 `state_changed`. |
| The owner tries to withdraw an approved request | 409 `state_changed`. |
| "Mark paid" on a `Waiting` request | 409 `state_changed`: it must be approved first. |
| A manager tries to mark a request paid | 403: only Admins mark paid. |
| A category used by an item is deleted | 409 `in_use` with the item count. |
| The person's manager changes while a request waits | The new manager can decide it; the old one no longer can (routing follows the current reporting line). |

## What a demo visitor must see working

The seeded story has the team lead's expense request waiting for the HR Admin. As the team lead: filing a request with two items in different categories and a sample receipt, editing it, seeing its status. As the HR Admin: approving the team lead's request and marking it paid, rejecting another with a reason, and the summary with figures for the year. As the team lead in My team: approving a direct report's request.
