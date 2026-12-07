# Cross-cutting rules

This chapter holds the rules that every module follows: dates and the organization's time zone, money and rounding, server-side paging, sorting and search, deletion, concurrent changes, audit entries, export to CSV and Excel, file attachments, custom fields, request conventions and user-written text. Every implementer reads it before building any module; the module chapters in this folder refer to these requirements by ID instead of repeating them.

Related chapters: the organization's time zone and currency settings are owned by [organization.md](organization.md); the schema and column types by [03-data-model.md](../03-data-model.md); the error response shape, route style, enum encoding and the generated client by [05-architecture.md](../05-architecture.md); file storage on disk and email by [08-self-hosting.md](../08-self-hosting.md); authorization mechanics by [04-security.md](../04-security.md); the confirmation dialog's look by [10-interface.md](../10-interface.md).

## Dates, times and the organization's time zone

Every organization has exactly one time zone (an IANA name such as `America/New_York`), chosen at setup and changeable by an Admin later ([organization.md](organization.md)). "Today", "this month", "this year" and every calendar date the system works out mean the date in that time zone. The reason: a company's working day must not change over at midnight UTC, which for a company in New York is 7 or 8 pm.

| ID | Requirement |
|---|---|
| X-01 | The API obtains the current instant only through one injected clock (`TimeProvider`). One service (called the organization clock here) turns that instant into the organization's local date and time using the organization's time zone. No other code reads the system clock or converts time zones on its own. Tests replace the clock with a fixed one. |
| X-02 | "Today" for any rule in any module is the organization clock's local date. "This month" is the calendar month containing today; "this year" is the calendar year containing today. |
| X-03 | A calendar date (joining date, end date, birth date, leave day, expense date, last working day, expiry date, holiday, task dates, offer validity date, offer joining date) is stored as a date with no time part and travels on the wire as `YYYY-MM-DD`. It is never converted between time zones. |
| X-04 | An instant (a moment something happened: created, decided, paid, read, checked in) is stored with its offset and travels on the wire as ISO 8601 in UTC with the offset `+00:00`, for example `2026-12-06T14:05:00+00:00` ([05-architecture.md](../05-architecture.md) API-62). The frontend displays every instant in the **organization's** time zone, not the browser's, so that two people in different places see the same local time for the same event. |
| X-05 | A time of day (shift start, shift end) is stored as a local time with no date and no offset and travels as `HH:mm:ss` (seconds always `00`) and is shown as `HH:mm`. It is read in the organization's time zone. |
| X-06 | Where an instant must be shown or filtered as a date (for example "paid on", "submitted on", "the 7 days of sign-ins"), the date is the organization-local date of that instant. |
| X-07 | Date ranges in rules and in filters include both ends. "Within N days of today" means from today − N to today + N inclusive, unless a rule says "before" or "after" only. |
| X-08 | Changing the organization's time zone changes how instants are displayed and which local date future instants fall on. It never rewrites stored calendar dates or stored instants. |

Worked example (X-02, X-06). The organization's time zone is `America/New_York` (UTC−5 in December). An expense is marked paid at `2026-12-07T03:30:00Z`. Its organization-local instant is 6 December 2026, 22:30, so "paid on" is `2026-12-06` and it counts in December 2026 and in a filter ending on 6 December.

## Money and rounding

| ID | Requirement |
|---|---|
| X-10 | Every organization has exactly one currency, an ISO 4217 code chosen at setup ([organization.md](organization.md)). Every amount in the organization (pay, components, offers, loans, expenses) is in that currency. No record stores a currency of its own, and no total ever adds amounts of different currencies. |
| X-11 | The currencies offered at setup are only those whose ISO 4217 minor unit is two digits (for example USD, EUR, GBP, AED). Amounts are stored as `numeric(14,2)` ([03-data-model.md](../03-data-model.md) DM-19) with exactly two decimals; the input limit is 9,999,999,999.99 (X-12). The demo organization uses US dollars. |
| X-12 | An amount typed by a person must be greater than zero unless the field's rule says otherwise, at most 9,999,999,999.99, and have at most two decimals. An input with more decimals is refused with a validation error on that field; it is never silently rounded. |
| X-13 | A computed amount (a percentage of an amount) is rounded to two decimals, **half away from zero** (`MidpointRounding.AwayFromZero`), at the moment it is computed, line by line. A total is the sum of the already rounded lines and is never rounded again. One shared function performs this rounding and is unit-tested. |
| X-14 | A percentage is stored as `numeric(5,2)`: greater than 0 and at most 100, with at most two decimals. |
| X-15 | Amounts are displayed with the browser's `Intl.NumberFormat` using locale `en-US` and the organization's currency, for example `$4,000.00`. In CSV and Excel exports an amount is a plain number with two decimals and no symbol or thousands separator (X-52). |

Worked example (X-13). A component is 7.5% of a basic salary of 3,333.33: 3,333.33 × 7.5 ÷ 100 = 249.99975, rounded to 250.00. A component of 1% of 1,234.50 is 12.345, rounded half away from zero to 12.35. Two such lines total 262.35.

## Lists: paging, sorting, search and filters

Every list endpoint pages, sorts and searches on the server. The browser never loads a whole table to filter it, because client-side filtering gives wrong counts and slow lists.

| ID | Requirement |
|---|---|
| X-20 | Every list endpoint accepts `page` (1-based, default 1), `pageSize` (default 25, minimum 1, maximum 100), `sort`, `q` and the typed filters the module chapter names. It returns `{ "items": [...], "total": <number>, "page": <number>, "pageSize": <number> }` (API-57), where `total` counts every row that matches the filters and search. A `pageSize` outside 1–100 or a `page` below 1 is refused with a validation error. A `page` beyond the last page returns an empty `items` with the correct `total`. |
| X-21 | `sort` holds one field name, optionally prefixed with `-` for descending (for example `sort=-submittedAt`, [05-architecture.md](../05-architecture.md) API-58). Only the fields the endpoint documents as sortable are accepted; any other name is a validation error. Each list documents its default sort. The server always appends the record's ID as the last sort key so that paging is stable when values tie. |
| X-22 | `q` is a free-text search: it is trimmed, may be at most 100 characters, and matches case-insensitively as a substring against the columns the list documents (for example name, employee number, title). Wildcard characters typed by the user (`%`, `_`) are matched literally. An empty `q` means no search. |
| X-23 | Filters are typed parameters (enum values, IDs, dates). An unknown enum value or a malformed date or ID is a validation error, not an empty result. Date-range filters follow X-07. |
| X-24 | Every list is restricted to what the caller may see before paging is applied, so `total` never reveals records the caller cannot open ([04-security.md](../04-security.md)). |
| X-25 | Feeds that grow without limit (announcements, notifications, praise, the audit trail) use the same parameters with the default page size the module chapter gives. |

## Deletion

| ID | Requirement |
|---|---|
| X-30 | A person (an employee record) is never deleted. No endpoint and no screen offers "delete" for a person; employment is ended and can be reactivated ([people.md](people.md)). The one exception, "Cancel invitation" for someone who never activated an account and has no history, is owned by [people.md](people.md). |
| X-31 | Every other record is really deleted: the row is removed, together with the rows that only exist as its parts (for example an expense request's items and their field values and attachments). There is no "deleted" flag, no recycle bin and no restore. |
| X-32 | A delete is refused while another record still refers to the one being deleted (a configuration row in use, such as a loan type that has loans). The refusal is HTTP 409 with a problem-details body whose `code` is `in_use` and whose `references` list each referring kind with a count, for example `[{ "entityType": "Loan", "count": 3 }]`. The interface shows it as a sentence ("This loan type is used by 3 loans."). Each module chapter states what counts as "in use". The database enforces it with `NO ACTION` foreign keys, so a forgotten check fails safely, except for audience arrays ([03-data-model.md](../03-data-model.md) DM-160), which the handler checks. |
| X-33 | Every delete asks for confirmation through the one confirmation dialog of the application. Because every delete is permanent, deleting a record that has a name or title (a category, type, folder, policy, asset, document type, announcement, candidate) asks the user to type that name. Deleting a record without a name (a comment, a like, a praise, a single attachment) and every action that is not a delete (approve, reject, withdraw, mark paid, return an asset) use a plain confirmation. No dialog asks for a password. |
| X-34 | Every delete writes an audit event (X-45) that names the record and its label, so that the trail keeps who removed what after the row is gone. |

## Requests, decisions and concurrent changes

Error codes named in the rules chapters (`in_use`, `conflict`, `state_changed`, `last_admin`, `last_compensation_holder` and the others) are the second part of the catalogue code of [05-architecture.md](../05-architecture.md); for example `in_use` is `common.in_use`.

| ID | Requirement |
|---|---|
| X-40 | The status that means "awaiting a decision" is called **Waiting** in the interface and `waiting` on the wire (enum values travel as camelCase strings, [05-architecture.md](../05-architecture.md) API-61) in every request module (leave requests, attendance corrections, expenses, loans, documents, exits). Statuses travel as strings ([05-architecture.md](../05-architecture.md)). |
| X-41 | "Withdraw" removes a request that is still Waiting: the request and its parts are really deleted (X-31), an audit event records who withdrew it and when, and any notification that pointed at it now opens the "no longer exists" message (NTF-06 in [notifications.md](notifications.md)). A request that has left Waiting can never be withdrawn. There is no `Withdrawn` status anywhere. Leave is the exception: a leave request is cancelled, not withdrawn, and the cancelled request is kept with status `Cancelled` ([leave.md](leave.md) LEAVE-71). Every other request kind deletes on withdraw. |
| X-42 | Nobody decides their own request (X-48). Who may decide each kind of request and how a request is routed to its approvers follow the approval routing table in [01-product.md](../01-product.md); the case where nobody but the requester could decide is X-47. Each module chapter repeats the outcome for its own requests. |
| X-43 | Every decision (approve, reject, mark paid, mark paid out, mark completed, verify, record an offer answer) is a conditional update that changes the row only if it is still in the expected status ("… where status = Waiting"). When nothing changed because another person decided first, the API returns 409 with `code` `state_changed` and the current status, and the interface reloads the record. |
| X-44 | Every uniqueness rule in every chapter has a unique index behind it; a violation returns 409 with `code` `conflict` and the name of the field. A read-before-insert check may exist to give a friendlier message but is never the only guard. Ordinary edits of a record are last-write-wins; there are no row-version columns. |
| X-45 | Every command that changes data writes one audit event in the same transaction as the change: actor, action, the record and the changed fields ([dashboard-and-activity.md](dashboard-and-activity.md), ACT-01 to ACT-08). Notifications produced by the change are added in the same transaction as well (NTF-01). If the transaction fails, neither the change nor its audit event nor its notifications exist. |
| X-47 | **Automatic approval.** A step of a request that someone other than its requester must take (approve, mark paid, verify, approve an exit) is taken at once by the system when no person is an eligible decider for it. An eligible decider is a person who: is not the requester (for a termination, is neither the person leaving nor the Admin who filed it); has an activated account; whose access is not suspended; whose employment has not ended; and who may take that step under the routing table of [01-product.md](../01-product.md) PROD-13. The check runs when the request is filed and again whenever the request enters a state that waits for such a step. It also runs, in the same transaction, for every Waiting step affected by a change that can remove an eligible decider (suspending access, changing an account kind, changing a reporting manager, ending employment with an end date already passed), and once a day for every Waiting step through an `IDailyTask` of each module that owns a request kind, which covers an end date that has passed. The system records no decider (`decided_by` empty), the note "Approved automatically: no other approver", and the audit event `approval.auto-approved` naming the request, the requester and that reason. No notification is sent for the step. This applies to every request kind, the Admin-only kinds included (loans, exits, document verification, marking an expense paid). It is the only way a request is decided without a second person; [04-security.md](../04-security.md) AUTHZ-13 enforces it. A refusal at filing comes first: a request the rules refuse when it is filed (for example the resignation of the last Admin who can act, [exits.md](exits.md) EXIT-15) is never created, so it is never approved automatically. A loan's approval is automatic under this rule; its Paid out and Completed steps never are, and are recorded under LOAN-17 and LOAN-18 of [compensation-and-loans.md](compensation-and-loans.md). People's use cases for the four changes above that can remove a decider call every registered `IWaitingSteps` before saving; each owning module's daily task calls its own. A step whose approval-time check fails (for example LEAVE-63 or EXIT-11) is not taken and stays Waiting, the change that triggered the check still commits, and the next daily run tries again; the requester can withdraw or edit it meanwhile. |
| X-48 | **Acting on oneself.** Nobody decides, edits or changes access on their own record through an Admin or compensation action: an Admin cannot approve or decide their own request (X-42), suspend, restore, end, reactivate or cancel their own record, change their own account kind, grant or revoke their own compensation permission, edit their own punches, mark their own full day, adjust their own leave balance, or change their own pay structure, even when holding the compensation permission. The self-service edits of [people.md](people.md) PPL-03 (own contact details, emergency contact, picture) remain. Such a request answers 403 with the self-change code ([04-security.md](../04-security.md) AUTHZ-14). |

## Export to CSV and Excel

| ID | Requirement |
|---|---|
| X-50 | Export is produced by the API, never in the browser, in two formats: CSV and Excel (`.xlsx`). There is no PDF export; pages that people want on paper have a clean print layout instead ([10-interface.md](../10-interface.md)). No export library is shipped to the browser. |
| X-51 | The lists that offer export at launch are: employees (the directory list in the Organization area), companies, and loans. Each export endpoint accepts the same filters, search and sort as its list, ignores paging, and exports every matching row the caller may see. More than 10,000 matching rows is refused with 422 `export_too_large` and the message "Narrow the filters to 10,000 rows or fewer." |
| X-52 | The exported columns are the list's columns with English header labels. Calendar dates are written as `YYYY-MM-DD`; instants as the organization-local date and time `YYYY-MM-DD HH:mm`; amounts as plain numbers with two decimals; statuses and other enum values as the member name in sentence case, words split at each capital (`PaidOut` is written "Paid out"), so the API needs no copy of the web app's labels (D76). In Excel, amounts are numeric cells and dates are date cells; everything else is a text cell. |
| X-53 | CSV is UTF-8 with a byte-order mark (so that Excel opens accented names correctly), comma-separated, CRLF line ends, quoted according to RFC 4180. |
| X-54 | Any text cell whose value starts with `=`, `+`, `-`, `@`, a tab or a carriage return is written with a leading apostrophe, in both formats, so that a spreadsheet never runs a typed value as a formula. |
| X-55 | The file name is `<list>-<today>.<ext>`, for example `loans-2026-12-06.xlsx`. Pay columns are included only for a caller who holds the compensation permission ([compensation-and-loans.md](compensation-and-loans.md)). Each export writes an audit event naming the list and the row count. |

## File attachments

| ID | Requirement |
|---|---|
| X-60 | Every uploaded file is one attachment record that belongs to exactly one owner record (owner kind and ID), with the original file name, content type, size in bytes, the storage key, who uploaded it and when. No record keeps file URLs in a text or JSON column. The file itself lives in the storage described in [08-self-hosting.md](../08-self-hosting.md); the database holds no file content. |
| X-61 | A file may be at most 5 MB ([04-security.md](../04-security.md) SEC-54). Accepted types are PDF, PNG, JPEG and WebP, decided from the file's content, not only its name ([04-security.md](../04-security.md)). Each module chapter gives the number of files an owner may have. |
| X-62 | A file can be downloaded by exactly the people who may read its owner record. Downloads go through the API, which checks that rule every time; there are no public file URLs. |
| X-63 | Deleting the owner record deletes its attachments and their stored files. A file is uploaded together with, or after, the record it belongs to ([03-data-model.md](../03-data-model.md) DM-111); there is no "uploaded, not yet attached" state and no clean-up job. |
| X-64 | In a demo organization nobody uploads a file. Wherever a file is needed the visitor picks one of the built-in sample files, and the attachment record points at that read-only sample. Sample files are shared by all demo organizations and are never deleted with an owner ([09-demo.md](../09-demo.md)). Self-hosted organizations upload real files. |

## Custom fields

Expense categories and employee document types let an Admin define extra fields that each item or document must carry. Both use the same rules.

| ID | Requirement |
|---|---|
| X-70 | A custom field has a name (1–100 characters, unique within its category or document type, case-insensitively after trimming), a type (`Text`, `Number` or `Date`), a "mandatory" flag and a display order. A category or document type has at most 20 fields. |
| X-71 | When an item or document is saved, its field values are checked against the definitions loaded from the database: every mandatory field has a value that is not empty after trimming; a `Number` value parses as a decimal number with `.` as the decimal separator and no thousands separator; a `Date` value is a valid `YYYY-MM-DD`; a `Text` value is at most 500 characters. A value for a field that does not belong to the item's category or the document's type, an unknown field ID, or two values for the same field are refused. Each failure is a validation error naming the field. |
| X-72 | A field's type cannot be changed while any value exists for it (409, `in_use`). A field cannot be deleted while any value exists for it (X-32). Renaming a field, reordering, and switching the mandatory flag are always allowed; a new or newly mandatory field applies to saves made after the change and never invalidates stored items or documents. |

## User-written text

| ID | Requirement |
|---|---|
| X-80 | Every text input is trimmed at both ends before it is validated and stored. A required text that is empty after trimming is missing. Line ends are stored as `\n`; other control characters except tab are removed. Each module chapter gives every text field's maximum length; a longer value is refused, not cut. |
| X-81 | User-written text is plain text. It is never rendered as HTML or Markdown; line breaks are preserved when displayed; nothing is turned into a link automatically. |
| X-82 | A name that must be unique (a category, type, folder, loan type, salary component) is compared case-insensitively after trimming, within the scope the module gives (normally the organization). The unique index enforces the same comparison; the mechanism (a case-insensitive collation on each name column) is stated in [03-data-model.md](../03-data-model.md) DM-25. |
| X-83 | A mention of a person inside text (announcements, comments, record comments) is written as the token `@[<employeeId>]` in the stored text. The server extracts the mentioned IDs, checks that each is an employee of the organization who is allowed to see the text (the module chapter says who), and refuses the save otherwise. When displayed, each token is replaced by the person's current full name. |
