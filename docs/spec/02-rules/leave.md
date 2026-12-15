# Leave

This chapter holds the business rules for leave: leave policies and who is in scope of each, the leave year, grants and accrual, proration for people who join during a period, carry-forward and the yearly reset, balances and manual adjustments, requests counted in working days with half days, balance reservation by waiting requests, the overlap rule, approval, and cancellation. Read it if you build leave policies, balances, leave requests or anything that shows who is away. The calculations here are where errors are most likely; every one has a worked example, and each example is meant to become a test.

Related chapters: the shift in force and the holiday on a date in [shifts-and-holidays.md](shifts-and-holidays.md) (SHF-21, SHF-33); how leave shows in attendance and the rule that full-day leave and check-ins never coexist in [attendance.md](attendance.md) (ATT-24, ATT-70); the employment window and reactivation in [people.md](people.md); approval routing in [01-product.md](../01-product.md); dates, decisions and audit in [cross-cutting.md](cross-cutting.md); notifications in [notifications.md](notifications.md); the "who is away" tiles in [dashboard-and-activity.md](dashboard-and-activity.md); the schema in [03-data-model.md](../03-data-model.md).

## What this module is for

An Admin defines **leave policies** (for example "Annual leave", 24 days a year, paid). Each policy applies to an audience of people. For a paid policy each person in scope earns days over time, may carry some into the next year, and spends them by requesting leave; an unpaid policy has no balance. A person asks for a range of dates; the server counts only the working days of the person's shift, skipping holidays, with an optional half day on any of them; the request waits for the person's manager or an Admin, reserving the days meanwhile.

All counting happens on the server. The browser shows the count the server returns and never applies its own rule.

Out of scope: hourly leave, negative-balance allowances per policy, an Admin override that approves beyond the balance (an adjustment does that job, LEAVE-37), a leave year other than the calendar year, a monthly reset, leave encashment and pay effects, proration or claw-back when someone leaves or loses eligibility, partial cancellation of approved leave (it is cancelled whole and refiled, LEAVE-73), editing a request after it was submitted, and filing leave on someone else's behalf.

## Entities in plain words

- **Leave policy**: name, colour, type (paid or unpaid), and for paid policies the entitlement per leave year, accrual frequency, grant timing, reset rule and carry-forward cap; a waiting period after joining; validity dates; an audience.
- **Leave request**: the person (always the one who filed it), the policy, the date range, a reason, its status, who decided or cancelled it, when, and the decision note.
- **Leave half day**: the halves of the working days a request covers, one entry per half (`Morning` or `Afternoon`) of each date, each worth 0.5 day; a full day is its two halves. Halves of Waiting and Approved requests are **live**. In this chapter a **leave day** means the live halves a person holds on one date.
- **Balance adjustment**: an Admin's statement that one person's balance in one paid policy is a given number of days at the start of a given date, with a reason; at most one per person and policy.
- There is no stored balance. A balance is computed from the policy, the person's employment, the adjustment and the live leave days whenever it is needed.

## Leave policies

| ID | Requirement |
|---|---|
| LEAVE-01 | A leave policy has: **name** (required, 1–100, unique within the Organization, case-insensitive after trimming); **colour** (one of the eight selectable colours); description (0–500); **type** `Paid` or `Unpaid`; **waiting period** after joining (a number 0–999 and a unit `Days`, `Months` or `Years`; default 0 days); **valid from** (required date) and **valid until** (optional date, not before valid from); and an **audience** (LEAVE-10). |
| LEAVE-02 | A paid policy also has: **entitlement** per leave year (a number of days greater than 0 and at most 366, with at most two decimals, for example 24, 20 or 12.5); **accrual frequency** `Yearly` (the entitlement in one grant per year) or `Monthly` (one twelfth of it per calendar month, LEAVE-23); **grant timing** `StartOfPeriod` (default) or `EndOfPeriod`; **reset** `Yearly` (default) or `Never`; and, only when reset is `Yearly`, an optional **carry-forward cap** (0 to 366 days, at most two decimals). An unpaid policy has none of these fields; a request that sends them for an unpaid policy is refused as a field error (400 `validation_failed`). Every leave quantity that is stored or computed (entitlement, cap, grant, adjustment, balance) is a number of days with at most two decimals; a typed value with more decimals is refused, never rounded (as X-12 does for amounts). Requests stay in half days (LEAVE-41). |
| LEAVE-03 | An unpaid policy has no balance, no grants and no adjustments. Requests against it are always allowed as far as balance goes; every other rule (scope, working days, overlap, attendance, approval) applies. |
| LEAVE-04 | Only an **Admin** creates, edits and deletes policies. **Anyone signed in** sees the policies they are in scope of (name, type, entitlement, accrual and reset in words). |
| LEAVE-05 | Balances are always computed from the policy as it is now (LEAVE-34), so editing entitlement, accrual, grant timing, reset, cap, waiting period or validity changes every balance under the policy, including grants of past periods. The form says so. The type cannot be changed once the policy has any request or adjustment (409, `code` `policy_in_use`). |
| LEAVE-06 | A policy is **in use**, and its deletion is refused (X-32), while any leave request (in any status) or adjustment names it. A policy that should no longer be used gets a valid-until date instead. |

## Who is in scope of a policy

| ID | Requirement |
|---|---|
| LEAVE-10 | A policy's audience is one scope with a list of IDs: `Everyone` (no IDs), `Company` (one or more companies), `Department` (one or more departments) or `Employees` (one or more people). Every ID must be a record of the Organization; an empty list is refused for every scope except `Everyone`. Announcements use the same audience shape ([announcements-and-praise.md](announcements-and-praise.md)). |
| LEAVE-11 | Scope is **live**: a person is in scope when, at the moment of the check, the scope is `Everyone`, or their current company is in the list, or their current department is in the list, or they are in the list. No list of people is ever stored for a policy. |
| LEAVE-12 | Scope is checked when balances are listed (a person sees a balance only for policies they are in scope of now) and when a request is submitted (refused with 422, `code` `not_in_policy`, when the person is not in scope). It is not checked again at approval or cancellation: a request submitted while in scope stays decidable after the person moves. |
| LEAVE-13 | Because scope is live, a person who moves into a policy's audience is treated as if they had always been in it: their balance is computed from their eligibility start (LEAVE-22). A person who moves out no longer sees the policy among their balances; their requests under it keep their status and history. |

## The leave year, periods and grants

| ID | Requirement |
|---|---|
| LEAVE-20 | The **leave year** is the calendar year, 1 January to 31 December, for every person and every policy. Dates are the Organization's local dates (X-02, X-03). |
| LEAVE-21 | A paid policy's **periods** are calendar years (accrual `Yearly`) or calendar months (accrual `Monthly`). Each period is computed from the calendar directly, never by stepping from the previous period, so a period never drifts (for example, never "the 28th of every month after February"). |
| LEAVE-22 | A person's **eligibility window** for a policy starts on the later of (joining date + waiting period) and the policy's valid-from date, and ends on the earlier of the person's end date and the policy's valid-until date (or is open-ended). Adding months or years to a date keeps the day of the month, clamped to the last day of a shorter month: joining 2026-01-31 with a 1-month waiting period gives 2026-02-28. |
| LEAVE-23 | For every period whose grant date (LEAVE-24) falls inside the eligibility window, the person receives one **grant**. The **full grant** of a period is the entitlement for a `Yearly` policy. For a `Monthly` policy it is the entitlement ÷ 12, rounded to two decimals with halves away from zero, for January to November, and the entitlement minus eleven times that value for December, so that a whole year grants exactly the entitlement. When the eligibility window starts after the first day of the period (the person joins, ends their waiting period or the policy becomes valid during it), the grant is full grant × (eligible days in the period) ÷ (days in the period), rounded to the nearest half day: multiply by 2, round to the nearest whole number with halves away from zero, divide by 2. A full grant is never rounded to a half day. When eligibility ends (the end of employment or of the policy's validity), nothing is prorated or taken back: grants already dated stay whole, and a period whose grant date falls after the end grants nothing. One shared, unit-tested function does both roundings. |
| LEAVE-24 | The **grant date** is the first eligible day of the period for `StartOfPeriod`, and the last day of the period for `EndOfPeriod`; a period grants nothing when its grant date is outside the eligibility window (LEAVE-23). A grant counts in a balance from its grant date on. There is no daily accrual inside a period: until the grant date the period adds nothing, and on it the period adds its whole grant. Leave days and grants outside the person's employment (before the joining date or after the end date) count nothing; after a reactivation, the joining date is the new one, so leave days and grants of the earlier employment no longer count ([people.md](people.md) PPL-85). |

Worked example (LEAVE-23, yearly). Policy "Annual leave": paid, 24 days, `Yearly`, `StartOfPeriod`. 2026 has 365 days.

| Joining date | Eligible days in 2026 | 24 × days ÷ 365 | Grant for 2026 | Grant date |
|---|---|---|---|---|
| 2025-09-01 | 365 | full year | 24 | 2026-01-01 |
| 2026-02-10 | 325 (10 Feb – 31 Dec) | 21.370 | 21.5 | 2026-02-10 |
| 2026-07-01 | 184 | 12.099 | 12.0 | 2026-07-01 |
| 2026-12-31 | 1 | 0.066 | 0.0 | (no days granted) |

With a waiting period of 3 months, the person who joined on 2026-07-01 becomes eligible on 2026-10-01: 92 days, 24 × 92 ÷ 365 = 6.049, grant 6.0 on 2026-10-01.

Worked example (LEAVE-23, monthly). Policy "Annual leave (monthly)": paid, 20 days a year, `Monthly`, `EndOfPeriod`, reset `Never`. The full monthly grant is 20 ÷ 12 = 1.6667, rounded to 1.67 for January to November; December's is 20 − 11 × 1.67 = 1.63, so a whole year grants exactly 20.00. A person joins on 2026-02-20. February 2026 has 28 days; eligible days 20–28 = 9; 1.67 × 9 ÷ 28 = 0.537, rounded to the nearest half day 0.5, granted on 2026-02-28. March adds 1.67 on 2026-03-31, April 1.67 on 2026-04-30. As of 2026-05-10 the person has been granted 0.5 + 1.67 + 1.67 = 3.84 days; May's grant arrives on 2026-05-31.

Worked example (leaving). The "Annual leave" person who joined 2025-09-01 has an end date of 2026-06-30. Their 2026 grant of 24 dated 2026-01-01 stays whole: nothing is prorated when eligibility ends. If they took 15 days in 2026, their balance at the end date is 9.00; nothing happens automatically, and settling it is outside the product. Under the monthly policy of the previous example with `StartOfPeriod`, the grants of 1 January to 1 June (6 × 1.67 = 10.02) stay, and July to December grant nothing.

## Carry-forward and the yearly reset

| ID | Requirement |
|---|---|
| LEAVE-30 | A policy with reset `Yearly` resets at the start of every 1 January that falls after the person's eligibility start, whatever the accrual frequency. A policy with reset `Never` never resets and its balance accumulates. There is no monthly reset. |
| LEAVE-31 | At a reset, a positive balance larger than the carry-forward cap is reduced to the cap; an empty cap means 0, so unused days are dropped unless a cap is set. A balance at or below the cap, including a negative balance, is carried unchanged. The amount dropped appears in the history (LEAVE-35). |
| LEAVE-32 | On a date where several things happen, they apply in this order: the reset, then grants, then adjustments, then leave days. On 1 January the reset therefore runs before the new year's `StartOfPeriod` grant, and a 31 December `EndOfPeriod` grant is part of the balance that the next day's reset caps. |

Worked example (LEAVE-30 to LEAVE-32). "Annual leave" (24 days, `Yearly`, `StartOfPeriod`, reset `Yearly`, cap 5). Ravi joined on 2025-03-10. 2025: eligible 297 days, 24 × 297 ÷ 365 = 19.529, grant 19.5 on 2025-03-10. He takes 12 days in 2025; balance at the end of 31 December 2025: 7.5. On 2026-01-01 the reset caps it to 5 (2.5 dropped), then the 2026 grant adds 24: 29.0. With no cap the reset would leave 0 and the grant would make it 24.0. With reset `Never` there is no reset: 7.5 + 24 = 31.5.

## Balances

| ID | Requirement |
|---|---|
| LEAVE-33 | A paid balance is computed by one pure function from: the policy, the person's joining and end dates, the person's adjustment in that policy (if any), the live half days in that policy with their current cost (LEAVE-41), and a date. It replays, in date order and in the order of LEAVE-32, the resets, grants, the adjustment and the leave days up to the end of that date. Nothing about a balance is stored, so no balance can go stale. |
| LEAVE-34 | The balance of a paid policy is shown for today (the Organization's date) with these figures, all for the current leave year: **carried forward** (the balance just after this year's reset, or after 31 December for `Never`); **granted** (grants dated this year up to today); **adjusted** (the change made by an adjustment dated this year up to today: the adjustment's value minus the balance just before it); **taken** (cost of Approved leave days from 1 January to today); **balance** = carried forward + granted + adjusted − taken; **booked** (cost of Approved leave days after today in this year); **waiting** (cost of leave days of Waiting requests in this year); **available now** = the lowest projected balance (LEAVE-60) at the end of any date from today to 31 December of the current year, which is the number of days that can still be requested for today. When every grant of the year has already arrived (a yearly `StartOfPeriod` policy), available now equals balance − booked − waiting. When the person has live leave days next year, their booked and waiting figures for next year are shown separately. |
| LEAVE-35 | The balance has a history: every reset (with the amount dropped), grant, adjustment and leave day in date order, with its amount and the running balance. |
| LEAVE-36 | Balances are visible to **self**, to the **manager of the person** and to **Admins**. |

Worked example (LEAVE-34). Continuing with Ravi, as of 2026-06-15: carried forward 5.0; granted 24.0; adjusted 0; taken 8.0 (approved days up to today); balance 21.0; booked 3.0 (approved days in July); waiting 2.0 (a Waiting request in August); available now 16.0 (the projected balance after the August days, the lowest until 31 December, equal to 21 − 3 − 2 because no further grant is due this year).

## Balance adjustments

| ID | Requirement |
|---|---|
| LEAVE-37 | An **Admin** may adjust a person's balance in a paid policy by stating what the balance is at the start of an effective date. An adjustment has a balance (between −366 and 366, at most two decimals), an effective date (in the current leave year and not after today; default today) and a reason (1–500 characters). At the start of the effective date the balance becomes that value; resets, grants and leave days before it no longer affect the balance, and those from that date on apply as usual (LEAVE-32 puts the adjustment after a same-day reset and grant). An Admin cannot adjust their own balance ([cross-cutting.md](cross-cutting.md) X-48). |
| LEAVE-38 | A person has at most one adjustment per policy (unique index). A new adjustment replaces the previous one; the previous values stay in the audit trail, and every adjustment writes an audit event with the balance before and after. |
| LEAVE-39 | The adjusted balance is part of the balance like any other: the next reset caps it, and later leave days can take it below zero only as far as LEAVE-61 allows. |

## Counting requested days

| ID | Requirement |
|---|---|
| LEAVE-40 | A date is a **working day** for a person when: it is inside their employment; a shift is in force on it (SHF-21); its weekday is a working day of that shift (SHF-05); and it is not a holiday for the person (SHF-33). |
| LEAVE-41 | Each live half day **costs** 0.5 (so a full day costs 1) when its date is a working day **at the time the cost is read**; otherwise it costs 0. Costs are computed on read, never stored, so a holiday added later, a shift change or a change to a shift's working days changes the cost of the affected live days from that moment, and the balance follows. |
| LEAVE-42 | When a request is submitted for a range, the server creates, for each date of the range that is a working day at that moment, the halves the requester chose for it (both halves by default; morning only or afternoon only for a half day). Dates that are not working days get no half days and are listed back as "not counted: weekend" or "not counted: holiday <name>". A morning or afternoon portion may be chosen for any working day of the range; a portion for a date that is not a working day is refused as a field error (400 `validation_failed`). |
| LEAVE-43 | A request whose range contains no working day is refused (422, `code` `no_working_days`). The request's total is the sum of its days' costs. |
| LEAVE-44 | The request form asks the server for a preview of the days and their cost for the chosen range, person and policy before submitting; the browser has no working-day logic of its own. The preview runs the same function as submission. |

Worked examples (LEAVE-40 to LEAVE-43). Shift "Standard", Monday to Friday; holiday set with 2026-12-25 "Christmas Day" and 2027-01-01 "New Year's Day".

- **A holiday inside the range.** Thursday 2026-12-24 to Monday 2026-12-28: 24 Dec working; 25 Dec holiday; 26 and 27 Dec weekend; 28 Dec working. Two leave days, cost 2. With the afternoon of 28 Dec as the portion: cost 1.5.
- **A shift that changes inside the range.** A person is on Monday-to-Friday until 2026-12-12 and on a Sunday-to-Thursday shift from Sunday 2026-12-13. Thursday 10 to Wednesday 16 December: 10 and 11 Dec (Thu, Fri) working on the old shift; 12 Dec (Sat) weekend; 13 to 16 Dec (Sun to Wed) working on the new shift. Six leave days, cost 6.
- **A request across the year boundary.** Wednesday 2026-12-30 to Monday 2027-01-04: 30 and 31 Dec working; 1 Jan holiday; 2 and 3 Jan weekend; 4 Jan working. Three leave days: two in the 2026 leave year, one in 2027.
- **A holiday added after approval.** An Approved request for Monday 2026-06-08 to Friday 2026-06-12 costs 5. An Admin then adds 2026-06-10 to the person's holiday set: the request now costs 4, and the person's balance is 1 day higher at once.

## Submitting a request

| ID | Requirement |
|---|---|
| LEAVE-50 | **Self** submits leave for themself only. Nobody files leave for another person; an Admin who must record leave a person could not request (for example in the previous leave year) uses a balance adjustment (LEAVE-37). |
| LEAVE-51 | A request has a policy, a start date and an end date (start not after end; at most 366 calendar days), which halves of each working day it covers (both by default), and an optional reason (0–500). It is refused (422, naming the problem) when: any date is outside the person's employment (`outside_employment`); the start is before 1 January of the current leave year or the end is after 31 December of the next leave year (`outside_leave_years`); any date is outside the policy's validity (`outside_policy_validity`); the person is not in scope (`not_in_policy`); it has no working day (`no_working_days`). Dates earlier in the current leave year are allowed (for example sick leave for yesterday). |
| LEAVE-52 | **A day cannot be requested twice.** A person has at most one live half day per date and half across all policies, enforced by a unique index on (person, date, half) over live half days. A request that includes a half already held by a live request is refused (409, `code` `leave_overlap`, listing the dates). A full day therefore never overlaps a half day; a morning in one request and the afternoon of the same date in another are allowed. |
| LEAVE-53 | For a paid policy, the balance check of LEAVE-61 runs. For an unpaid policy it does not. |
| LEAVE-54 | All checks run on the server in the same transaction as the insert, after taking a lock on the person's record, so two requests submitted at the same moment cannot both pass a balance or overlap check that only one of them should pass. |
| LEAVE-55 | **Leave and attendance on the same day.** On a date that has punches, a request may not leave the person holding both halves: a full day is refused, and so is a half day when the other half is already held by a live request (422 at submission, `code` `days_have_attendance`, listing the dates; 409 at approval). A single morning or afternoon on such a date is allowed. Conversely, a check-in on a date with an Approved full-day leave day is refused by [attendance.md](attendance.md) ATT-70. |
| LEAVE-56 | A request cannot be edited after submission. To change it, the person cancels it while it is Waiting and submits a new one. |

## Balance check and reservation

| ID | Requirement |
|---|---|
| LEAVE-60 | The **projected balance** of a paid policy at the end of a date is the balance function (LEAVE-33) run to that date counting the leave days of both Approved **and Waiting** requests. Waiting requests therefore reserve balance. |
| LEAVE-61 | A paid request is accepted only if, with its own leave days added, the projected balance is not below zero at the end of any date from the earlier of today and the request's first day up to the last date that has a live leave day in that policy. Because a balance falls only on dates with leave days or an adjustment (a reset never turns a non-negative balance negative), it is enough to check those dates. Otherwise it is refused (422, `code` `insufficient_balance`) with the shortfall and the first date on which it occurs. |
| LEAVE-62 | Grants that arrive before a requested day count for it: a person may book June days against grants due by June. "Available now" (LEAVE-34) can therefore be lower than what can be booked for a later date; the request preview (LEAVE-44) shows the lowest projected balance the request would leave. |
| LEAVE-63 | At approval, the check of LEAVE-61 runs again (the request's days are already counted as Waiting). It fails only if something changed since submission (an adjustment, a policy edit, a holiday removed, another request approved for earlier dates by a different path). Then approval is refused (409, `insufficient_balance`) and the request stays Waiting. |

Worked example (LEAVE-61, year boundary). "Annual leave" with reset `Yearly`, cap 5, `StartOfPeriod` grant of 24. On 2026-12-01 Lea's projected balance for the end of 2026 is 2.0. She requests 2026-12-30 to 2027-01-04 (three leave days, previous example). Projected: end of 30 Dec 1.0; end of 31 Dec 0.0; 1 Jan reset (0 is under the cap) then grant: 24.0; end of 4 Jan 23.0. Never below zero: accepted. Had her balance been 1.0, the end of 31 Dec would be −1.0: refused with "short by 1 day on 2026-12-31".

Worked example (LEAVE-62, monthly accrual). "Flex days": paid, 18 days a year, `Monthly` (1.50 a month, December included), `StartOfPeriod`, reset `Never`. On 2026-03-05 Noah's balance is 1.0 after the 1 March grant. He requests Monday 2026-06-08 to Wednesday 2026-06-10 (3 days). Projected: grants on 1 April, 1 May and 1 June add 4.5, so 5.5 before 8 June; end of 8 June 4.5, 9 June 3.5, 10 June 2.5. Accepted. His "available now" stays 1.0, the lowest projected balance from today to 31 December (reached today, before the April grant): he could still take one day today without leaving June uncovered.

## States, approval and cancellation

| From | Action | To | Who | Effect |
|---|---|---|---|---|
| — | Submit | Waiting | self | Half days are live; the balance is reserved; eligible approvers are notified. |
| — | Submit, when no one is an eligible decider | Approved | (automatic) | Approved automatically under [cross-cutting.md](cross-cutting.md) X-47. |
| Waiting | Approve | Approved | manager of the person, or Admin; never the person | Re-checks LEAVE-55, LEAVE-63 and that no day is after the person's end date (409, `outside_employment`). Records who decided and when; optional note (0–500). |
| Waiting | Reject | Rejected | manager of the person, or Admin; never the person | Note required (1–500). The leave days stop being live; the reservation is released. |
| Waiting | Cancel | Cancelled | the person | The leave days stop being live; the reservation is released. |
| Approved | Cancel | Cancelled | manager of the person, or Admin; never the person | Allowed only when the first leave day is after today. Note required (1–500). The days return to the balance. |
| Rejected, Cancelled | — | — | — | Final. |

| ID | Requirement |
|---|---|
| LEAVE-70 | The statuses are `Waiting`, `Approved`, `Rejected` and `Cancelled` (X-40 for the word "Waiting"). Only Waiting and Approved requests have live leave days. |
| LEAVE-71 | A cancelled leave request is kept, not deleted, unlike a withdrawn request in other modules (X-41): approved leave that was cancelled must stay visible in the person's history and in the approver's record, and the same state is used for both ways of cancelling. |
| LEAVE-72 | Who may decide is evaluated at the moment of the decision ([01-product.md](../01-product.md) PROD-13; ORG-34, ORG-35). Nobody decides or cancels-after-approval their own leave (X-42). Every decision is a conditional update on the expected status (X-43). |
| LEAVE-73 | Approved leave is cancelled whole, never in part: to shorten or move future approved leave, the approver cancels it and the person files a new request. Approved leave whose first day is today or earlier cannot be cancelled by anyone; a correction of taken leave is made with a balance adjustment (LEAVE-37) and, if attendance is affected, an Admin edit. |
| LEAVE-74 | A Waiting request whose dates have all passed can still be approved or rejected; approval still checks LEAVE-55 against any punches on those dates. |
| LEAVE-75 | Each request shows the approver the person's available-now and projected balance, the days and their cost, and which of the approver's other reports are away on any of those dates. |

## Views

| ID | Requirement |
|---|---|
| LEAVE-80 | **My leave** (self): the balance of every paid policy the person is in scope of (LEAVE-34), with its history; their requests, newest first, with status; their approved and waiting leave over the year, with the holidays of their shift; the request form with the server preview (LEAVE-44). |
| LEAVE-81 | **My team** (manager of the person): Waiting requests of direct reports to decide; the team calendar of Approved leave days (Waiting days shown as such) by date; each report's balances. |
| LEAVE-82 | **Organization** (Admin): every request, filterable by status, policy, company, department, person and date range, paged and sorted on the server (X-20; default sort: first leave day descending); each person's balances and adjustments; policy management. |
| LEAVE-83 | "Who is away" on a date means people with an Approved leave day of cost greater than zero on that date; a half day shows as "morning" or "afternoon". |

## Edge cases

| Case | Expected result |
|---|---|
| A person joins on 31 December. | Their grant for that year is 0.0 (LEAVE-23); the next year's grant arrives on 1 January. |
| A person joins on 2026-01-31 with a waiting period of 1 month. | Eligible from 2026-02-28; the 2026 yearly grant is 24 × 307 ÷ 365 = 20.186, rounded to 20.0. |
| A policy becomes valid on 2026-07-01 for people who joined years ago. | Their 2026 grant is prorated from 1 July: 24 × 184 ÷ 365 = 12.0. |
| A policy's valid-until is 2026-09-30. | Nothing is prorated (LEAVE-23): a yearly `StartOfPeriod` grant of 24 dated 2026-01-01 stays whole; a monthly policy grants nothing after September. No request may include a date after 30 September under it. |
| A person leaves on 2026-06-30 under a yearly `EndOfPeriod` policy. | No 2026 grant: its grant date, 31 December, is after the end of eligibility. Grants of earlier years stay. |
| The entitlement of a policy is changed from 24 to 26 in June. | Every balance is recomputed as if it had always been 26 (LEAVE-05); the 2026 grant becomes 26 for people eligible all year. |
| A person moves from the Sales department into Engineering, which has its own policy. | They see Engineering's policy at once with grants from their eligibility start; Sales' policy disappears from their balances; their earlier Sales requests keep their status. |
| A request starts on a Saturday and ends on Sunday for a Monday-to-Friday person. | Refused with `no_working_days`. |
| Morning leave on Tuesday, then the person requests the afternoon of the same Tuesday. | Allowed (different halves). If both are approved the day is a full day of leave in attendance (ATT-24). Requesting the full Tuesday instead is refused with `leave_overlap`. |
| A person checked in on Wednesday and then requests a full day of leave for Wednesday. | Refused with `days_have_attendance`. A half day is allowed. |
| Approved leave starting tomorrow; the manager cancels it at 23:50 today. | Allowed (the first day is after today in the Organization's time zone). At 00:10 it is today and the cancellation is refused. |
| The person's end date is set inside an Approved leave. | Days after the end date cost nothing and are not shown in attendance (LEAVE-24). A Waiting request with days after the end date can no longer be approved; it is rejected or cancelled. |
| A holiday is removed from a date inside an Approved leave. | That day costs 1 again; the balance falls by 1 and may become negative. Nothing is refused or changed automatically; further paid requests are refused until the balance allows them. |
| Two Waiting requests together exceed the balance. | Impossible: the second is refused at submission because the first reserves its days (LEAVE-60, LEAVE-61). |
| The person is the team lead's direct report and the team lead is suspended. | Any Admin decides the request (ORG-34). |

## What a demo visitor must see working

- As the contributor: their balances (one yearly paid policy with carried-forward days and a cap, one monthly policy, one unpaid policy), each with its history; a Waiting leave request that waits for the team lead (seeded); submitting a new request with a holiday and a weekend inside the range and a half day at the end, with the server's preview showing what is counted; a refusal for exceeding the balance and one for overlapping an existing request; cancelling their own Waiting request.
- As the team lead: the contributor's Waiting request in My team with the contributor's balance and who else is away; approving or rejecting it and seeing the balance and the team calendar change; cancelling a report's Approved leave in the future.
- As the HR Admin: policy management with audiences by company, department and named people; a mid-year joiner whose grant is prorated to a half day; a balance adjustment ("balance is 10.0 from today") with its reason in the history; every request in the Organization, filterable.

## Open points

- None. The two-year request window (LEAVE-51) is confirmed by D69: no requests for a previous leave year; an Admin adjusts the balance instead.
