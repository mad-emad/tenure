# Compensation and loans

This chapter specifies the Compensation module (salary components, each person's pay structure, who may see pay, and the read-only payslip preview for the current month) and the Loans module (loan types and loans with their fixed status sequence). Implementers of the compensation and loan screens and endpoints read it in full; the implementer of the employee profile reads COMP-20 to COMP-26 (pay visibility).

It relies on [cross-cutting.md](cross-cutting.md) for money, rounding, dates, lists, deletion and decisions; on [01-product.md](../01-product.md) for the access concept and approval routing; on [people.md](people.md) for the employee record; and on [04-security.md](../04-security.md) for how the compensation permission is enforced.

## Compensation

### What it is for

Compensation shows what each person is paid: a monthly basic salary, the components added to or taken from it, and the benefits the organization provides. From that structure the system computes a **payslip preview** for the current month: a read-only view of earnings, deductions and net pay.

Out of scope, deliberately: pay periods, pay runs, stored payslips, tax, proration for joiners and leavers, overtime, unpaid-leave deductions, loan deductions, effective dates and a history of past salaries. The module is named "Compensation" everywhere (menu, page titles, routes, code); the word "payroll" is not used, because the module does not run payroll.

### Entities (in plain words; the schema is in [03-data-model.md](../03-data-model.md))

- **Salary component**: a named kind of pay line defined once for the organization, for example "Housing allowance". It has a name, an optional description, a kind (`Earning`, `Deduction` or `Benefit`) and an active flag.
- **Pay structure**: part of each employee's record, held apart from the rest of the record so that it is never loaded by accident. It holds the monthly basic salary and the payment method (`BankTransfer`, `Cash`, `Cheque`, `Other`).
- **Component assignment**: one salary component applied to one employee, either as a flat monthly amount or as a percentage of the basic salary.

### Salary components

| ID | Requirement |
|---|---|
| COMP-01 | A salary component has a name (1–100 characters, unique in the organization per X-82), a description (0–500 characters), a kind (`Earning`, `Deduction`, `Benefit`) and an active flag (default on). |
| COMP-02 | Holders of the compensation permission create, edit and delete salary components. Every Admin may read the list of components (names and kinds carry no one's pay). |
| COMP-03 | A component's kind cannot be changed while it is assigned to anyone (409, `in_use`), because that would silently move amounts between earnings and deductions. |
| COMP-04 | Switching a component off hides it from the list of components that can be newly assigned. Existing assignments stay and keep counting in every pay structure and preview until they are removed. |
| COMP-05 | A component cannot be deleted while it is assigned to anyone (X-32); the refusal names how many people have it. Switching it off is the alternative. |

### Pay structure

| ID | Requirement |
|---|---|
| COMP-10 | Every employee has a pay structure: a monthly basic salary (an amount ≥ 0.00, default 0.00, at most two decimals, X-12) and a payment method (default `BankTransfer`). A basic salary of zero is allowed and means "not set yet". |
| COMP-11 | A component assignment names one active component and one calculation: `Flat` with an amount (> 0, X-12) or `Percentage` with a percentage of the basic salary (> 0 and ≤ 100, X-14). An employee has a given component at most once (unique per employee and component). |
| COMP-12 | Holders of the compensation permission set the basic salary and payment method and add, change and remove component assignments, for any employee whose employment has not ended, never their own (X-48). Removing an assignment deletes it. |
| COMP-13 | A change to the pay structure applies at once to the structure and to the preview. Nothing records past salaries apart from the audit event (COMP-14); the screen says "Changes apply from now; no past figures are kept." |
| COMP-14 | Every change to the pay structure writes an audit event that names what changed (for example "basic salary", "component Housing allowance added") but **never** the amounts, percentages or previous values, so that the audit trail does not become a second place to read pay ([dashboard-and-activity.md](dashboard-and-activity.md), ACT-05). |
| COMP-15 | Every amount in a pay structure is in the organization's currency (X-10). No pay record stores a currency. |

### Who may see pay

| ID | Requirement |
|---|---|
| COMP-20 | **Self** sees their own pay structure and their own payslip preview, read-only, in the Me area. |
| COMP-21 | Among other people, only an **Admin who holds the compensation permission** sees anyone's pay structure or preview. An Admin without it, a manager of the person and every other employee never receive pay figures from any endpoint (profile, directory, export, offer, search, audit trail). |
| COMP-22 | The server decides visibility. Every response that may carry pay carries it only when the caller is allowed, and the employee profile response carries a boolean `canViewCompensation` that the interface uses to show or hide the Compensation tab. The client never works out pay visibility from the role or from configuration. |
| COMP-23 | The organization's first Admin (created at setup or at demo provisioning) holds the compensation permission. Only a holder grants or revokes it: a holder may grant it to another Admin and revoke it from another holder, never on themself (X-48). Only Admins can hold it; changing an Admin back to Employee removes it. |
| COMP-24 | At least one Admin always holds the compensation permission. Revoking it from the last holder, demoting the last holder to Employee, suspending their access or ending their employment while they are the last holder is refused (409 `people.last_compensation_holder`) with a message saying another Admin must be given the permission first. |
| COMP-25 | Granting or revoking the compensation permission writes an audit event naming who gave or removed it and for whom. |
| COMP-26 | The Organization area has a Compensation list visible only to holders of the compensation permission: one row per employee whose employment has not ended, with name, employee number, company, department, basic salary, gross pay and net pay (computed per COMP-31), paged, searchable by name and employee number, filterable by company and department, sortable by name, basic salary and net pay. |

### Payslip preview

The preview answers "what will this person's pay for this month look like with today's structure". It is computed every time it is opened, from the pay structure as it is at that moment, and nothing about it is stored.

| ID | Requirement |
|---|---|
| COMP-30 | The preview covers the current calendar month in the organization's time zone (X-02) and shows: the month name and year (for example "December 2026"); the employee's full name, employee number, job title, company and department; the payment method; an **Earnings** section; a **Deductions** section; the three totals; and, separately, a **Benefits** section. A banner reads "Preview computed from the current pay structure. This is not a payslip of record." |
| COMP-31 | The calculation, done on the server by one function that every screen uses: (1) each `Flat` assignment's line amount is its amount; (2) each `Percentage` assignment's line amount is basic salary × percentage ÷ 100, rounded per X-13; (3) **gross pay** = basic salary + the sum of the earning lines; (4) **total deductions** = the sum of the deduction lines; (5) **net pay** = gross pay − total deductions; (6) **total benefits** = the sum of the benefit lines. Benefits are shown and never added to gross or net. There is no other definition of these totals anywhere in the system. |
| COMP-32 | Earnings list "Basic salary" first, then the earning components in alphabetical order of name; deductions and benefits are listed alphabetically. Each line shows the component name, and for a percentage line the percentage beside the amount (for example "Transport allowance (10%)"). |
| COMP-33 | When total deductions exceed gross pay, net pay is shown as the negative number the calculation gives, with the warning "Deductions exceed gross pay." Saving such a structure is not refused. |
| COMP-34 | No proration or attendance is applied: someone who joined on the 20th, or whose last working day falls in this month, sees the full monthly figures with the note "No proration is applied." |
| COMP-35 | A preview is available for every employee whose employment has not ended before the first day of the current month. For anyone else the preview shows "No preview: employment ended on <date>." |
| COMP-36 | The preview has a print layout (A4 portrait, no navigation, organization name at the top). There is no PDF or spreadsheet export of a preview. |
| COMP-37 | The preview endpoint follows COMP-20 and COMP-21: self, or a holder of the compensation permission. |

**Worked example (COMP-31).** Basic salary 4,000.00. Assignments: Housing allowance (Earning, Flat 800.00); Transport allowance (Earning, 10%); Pension (Deduction, 5%); Health insurance (Benefit, Flat 150.00).

| Line | Calculation | Amount |
|---|---|---|
| Basic salary | — | 4,000.00 |
| Housing allowance | flat | 800.00 |
| Transport allowance (10%) | 4,000.00 × 10 ÷ 100 | 400.00 |
| **Gross pay** | 4,000.00 + 800.00 + 400.00 | **5,200.00** |
| Pension (5%) | 4,000.00 × 5 ÷ 100 | 200.00 |
| **Total deductions** | | **200.00** |
| **Net pay** | 5,200.00 − 200.00 | **5,000.00** |
| Health insurance (benefit) | flat, not in net | 150.00 |

**Rounding example.** Basic 3,333.33 with a 7.5% earning: 249.99975 → 250.00; gross 3,583.33.

### Edge cases

| Case | Expected result |
|---|---|
| Basic salary is 0.00 and a 10% earning is assigned | The earning line is 0.00; gross equals the sum of flat earnings. |
| A percentage of 100.01 or 0 is submitted | Validation error on the percentage. |
| The same component is added twice to one person | 409 `conflict`. |
| An inactive component is chosen for a new assignment | Validation error "This component is switched off." |
| An Admin without the compensation permission opens a profile | No Compensation tab (`canViewCompensation` is false); the pay endpoints return 403. |
| A team lead opens a direct report's profile | No pay is shown; the pay endpoints return 403. |
| A holder edits their own basic salary | 403 (X-48); another holder changes it. |

### What a demo visitor must see working

As the HR Admin: the Compensation list with every employee's basic, gross and net; a person's structure with components of all three kinds; editing a component assignment and seeing the preview change at once; the component catalogue. As the team lead or the contributor: their own payslip preview under Me, and no pay of anyone else anywhere.

## Loans

### What it is for

An employee asks the organization for a loan; an Admin approves or rejects it, records when it was paid out, and marks it completed once it has been repaid. Loans are status-only: the system records the request and where it stands.

Out of scope, deliberately: instalment schedules, interest, repayment amounts, outstanding balances and deductions from pay. A loan never appears in the payslip preview.

### Entities

- **Loan type**: a named kind of loan defined by the organization, for example "Salary advance". Name, optional description, active flag.
- **Loan**: one employee's loan: type, amount, reason, status, who decided it and when, an optional decision note or rejection reason, and the dates it was paid out and completed.

### Loan types

| ID | Requirement |
|---|---|
| LOAN-01 | A loan type has a name (1–100 characters, unique in the organization per X-82), a description (0–500 characters) and an active flag (default on). Admins create, edit and delete loan types; anyone signed in may read active ones (to choose one when asking for a loan). |
| LOAN-02 | Only active loan types can be chosen for a new loan or when editing a Waiting loan. Switching a type off does not affect existing loans, which can still be decided and progressed. |
| LOAN-03 | A loan type cannot be deleted while any loan refers to it (X-32). |

### Loans

| ID | Requirement |
|---|---|
| LOAN-10 | A person asks for a loan for themselves only (self): loan type (active), amount (> 0, X-12) and reason (1–1,000 characters). The new loan is `Waiting`. Nobody files a loan on another person's behalf. |
| LOAN-11 | While a loan is `Waiting`, its owner may edit the type, amount and reason, or withdraw it (X-41). Once it has left `Waiting`, the type, amount and reason are fixed for good; no endpoint changes them. |
| LOAN-12 | Loans are decided by **Admins only**, never by a manager (the access concept in [01-product.md](../01-product.md)). An Admin never decides or progresses their own loan. |
| LOAN-13 | When no Admin other than the owner is an eligible decider, the loan is approved automatically under X-47. |
| LOAN-14 | Each status change is its own action and its own endpoint; there is no general "change status" or "update" that writes a status. Each is a conditional update (X-43). |
| LOAN-15 | `Waiting` → `Approved` ("Approve"): an Admin other than the owner, with an optional note (0–500 characters). Records who decided and when. |
| LOAN-16 | `Waiting` → `Rejected` ("Reject"): an Admin other than the owner, with a required reason (1–500 characters). Records who decided and when. Final. |
| LOAN-17 | `Approved` → `PaidOut` ("Mark paid out"): an Admin other than the owner. The paid-out date is set by the server to today (X-02); it is not typed. When the loan was approved automatically (X-47) and no Admin other than the owner is eligible, the owner may record this step on their own loan; it is audited with the note "Recorded by the requester: no other approver". |
| LOAN-18 | `PaidOut` → `Completed` ("Mark completed", meaning fully repaid): an Admin other than the owner. The completed date is set by the server to today. Final. When the loan was approved automatically (X-47) and no Admin other than the owner is eligible, the owner may record this step on their own loan; it is audited with the note "Recorded by the requester: no other approver". |
| LOAN-19 | No other transition exists. In particular: an approved, paid-out or completed loan never goes back to `Waiting`; a rejected or completed loan never changes again; an approved loan cannot be rejected or cancelled (an Admin who does not want to grant it rejects it before approving). |
| LOAN-20 | Who sees loans: self sees their own loans (Me area); Admins see every loan (Organization area). A manager of the person does not see the person's loans. |
| LOAN-21 | The Organization loan list is paged and searchable by employee name and number, filterable by status, loan type and employee, sortable by submitted date (default newest first), amount and status. It offers CSV and Excel export (X-51) with columns employee, employee number, loan type, amount, status, submitted on, decided on, paid out on, completed on. |
| LOAN-22 | Notifications: a new `Waiting` loan notifies every Admin except the owner; approval, rejection and paid-out notify the owner ([notifications.md](notifications.md)). |
| LOAN-23 | A loan whose owner's employment ends keeps its status and can still be progressed by an Admin. The exit screen lists the person's loans that are `Approved` or `PaidOut`, for information only ([exits.md](exits.md)). |

### State machine

| From | Action | To | Who | Effect |
|---|---|---|---|---|
| — | Ask for a loan | `Waiting` (or `Approved` under X-47) | self | Notifies Admins. |
| `Waiting` | Edit | `Waiting` | self | Type, amount, reason change. |
| `Waiting` | Withdraw | (deleted) | self | X-41. |
| `Waiting` | Approve | `Approved` | Admin, not self | Decided by and at recorded; owner notified. |
| `Waiting` | Reject | `Rejected` | Admin, not self | Reason required; owner notified. Final. |
| `Approved` | Mark paid out | `PaidOut` | Admin, not self (the owner only under LOAN-17's exception) | Paid-out date = today; owner notified. |
| `PaidOut` | Mark completed | `Completed` | Admin, not self (the owner only under LOAN-18's exception) | Completed date = today. Final. |

Interface labels: Waiting, Approved, Paid out, Completed, Rejected.

### Edge cases

| Case | Expected result |
|---|---|
| Two Admins approve the same loan at once | One succeeds; the other gets 409 `state_changed` (X-43). |
| An Admin tries to approve their own loan | 403 with "You cannot decide your own request." |
| The owner tries to edit an approved loan | 409 `state_changed`; the fields are fixed. |
| A loan is asked for with an inactive type | Validation error on the type. |
| "Mark completed" on an `Approved` loan | 409 `state_changed`: it must be paid out first. |

### What a demo visitor must see working

As the contributor or team lead: asking for a loan, editing or withdrawing it while it waits, and later seeing it approved. As the HR Admin: the loan list with loans in every status, approving one, rejecting one with a reason, marking one paid out and one completed, and exporting the list.

