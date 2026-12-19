# Attendance

This chapter holds the business rules for check-in and check-out, how a day's status and hours are derived, the "Incomplete" day, the attendance percentage, Admin edits and "mark full day", attendance corrections and their approval, and how leave and attendance meet on the same day. Read it if you build anything that records, shows, corrects or summarizes attendance.

Related chapters: the shift in force on a date, the work date of an instant, overnight shifts and the holiday on a date in [shifts-and-holidays.md](shifts-and-holidays.md) (SHF-10, SHF-21, SHF-33); approved leave days and their portions in [leave.md](leave.md); the employment window in [people.md](people.md); approval routing in [01-product.md](../01-product.md); dates, decisions, deletion and audit in [cross-cutting.md](cross-cutting.md); notifications in [notifications.md](notifications.md); the dashboard tiles that read attendance in [dashboard-and-activity.md](dashboard-and-activity.md); the schema in [03-data-model.md](../03-data-model.md).

## What this module is for

A person checks in when they start work and checks out when they stop, possibly several times a day. The system records the moment from its own clock, files it under the right work date in the Organization's time zone, and derives the day's label (Present, Half day, Absent, Incomplete, Leave, Holiday, Weekend) from the punches, the person's shift, holidays and approved leave. Mistakes are fixed by a correction that someone else approves, or by an Admin edit with a reason.

Out of scope: location of any kind (no browser geolocation, no address lookup, no IP-based location, no map), fingerprint or other biometric check-in, device fingerprints, "late" and "left early" marks, automatic check-out, overtime and payable hours, and checking in on someone else's behalf.

## Entities in plain words

- **Attendance day**: one per person per work date that has at least one punch; it holds the punches. Its status and hours are derived, not stored.
- **Punch**: a check-in or a check-out at an instant, with its source (`Self`, `Admin`, `FullDay`, `Correction`) and who recorded it.
- **Attendance correction**: a request by a person to replace the punches of one of their work dates with one proposed check-in and check-out, with a reason and a decision.

## Check-in and check-out

| ID | Requirement |
|---|---|
| ATT-01 | **Self** checks in and checks out for themself only; nobody checks in for another person. The request carries no time, date, location or device data. The server takes the instant from its clock (X-01), and computes the work date with [shifts-and-holidays.md](shifts-and-holidays.md) SHF-10. No address, user agent or device detail is stored. |
| ATT-02 | A check-in is refused when: the work date is before the person's joining date or after their end date (422, `code` `outside_employment`); no shift is in force on the work date (422, `no_shift`); the person has approved full-day leave on the work date (409, `leave_day`, ATT-70); the last punch of that work date is already a check-in (409, `already_checked_in`). It is allowed on weekends and holidays (SHF-40, SHF-41), on a day with approved half-day leave, and while an earlier day is still Incomplete. |
| ATT-03 | A check-out is refused when the last punch of its work date is not a check-in (409, `not_checked_in`). A forgotten check-out on an earlier day is never closed by a later check-out: that day stays Incomplete until it is corrected (ATT-22). |
| ATT-04 | There is at most one attendance day per person and work date (unique index). It is created by the first punch of that date from any source (self check-in, Admin edit, "mark full day", approved correction) and nothing else creates it: filing a correction or reading a report never writes a day. A day whose last punch is removed is removed with it. |
| ATT-05 | The punches of a day, ordered by instant, must have strictly increasing instants, start with a check-in and alternate check-in and check-out. This is checked after every change, including a day left with a single punch, and a change that breaks it is refused (422, `invalid_sequence`). |
| ATT-06 | Every punch of a day has that day as its work date (SHF-10), and no punch instant is later than the current instant. Self punches meet this by construction; Admin edits and corrections are validated against it (422, `punch_outside_work_date`, `punch_in_future`). |
| ATT-07 | Removing a punch deletes it. There is no "deleted" or "superseded" flag on punches, so no calculation has a flag to forget. The audit event of the change keeps what was removed (X-45). |
| ATT-08 | Every change to punches writes an audit event whose actor is the signed-in person who made the change, never the person the attendance belongs to (X-45). |

### Hours worked

| ID | Requirement |
|---|---|
| ATT-12 | **Worked time** of a day = the sum, over consecutive check-in/check-out pairs, of (check-out instant − check-in instant), measured in real elapsed seconds; a final check-in without a check-out adds nothing. The result is kept in whole minutes (seconds divided by 60, rounded down) and shown as hours and minutes ("7 h 38 min"). Real elapsed time means a night that spans a daylight-saving change counts one hour more or less than the clock difference. |

Worked example (ATT-01, ATT-12, time zones). The Organization's time zone is `America/New_York` (UTC−5 in December). Maya is on a 09:00–17:00 shift. She checks in at `2026-12-07T13:58:21Z` (08:58 local, Monday 7 December), out at `17:31:05Z` (12:31), in at `18:15:40Z` (13:15) and out at `2026-12-08T01:20:02Z` (20:20 local on Monday 7 December; the work date is still Monday because Monday's duty period ended 3 h 20 min earlier and Tuesday's starts 12 h 40 min later). Worked: 3 h 32 min 44 s + 7 h 4 min 22 s = 10 h 37 min 6 s, kept as 637 minutes. Under a UTC clock the last punch would have been filed under 8 December; here it is not.

## A day's status

| ID | Requirement |
|---|---|
| ATT-20 | One pure function, **the day calculator**, decides every day's status, worked minutes, expected value and attended value. Its inputs are: the date, the punches of that work date, the shift in force (SHF-21), the holiday on the date (SHF-33), the approved leave portion on the date (none, full, morning or afternoon; [leave.md](leave.md)), the person's employment window, and the person's current work date (SHF-10 applied to now). The status is computed whenever it is read; it is never stored and never supplied by a client. Check-in, Admin edits, corrections, reports, summaries, My team and the dashboard all use this function, so the same day never shows two statuses on two screens. |
| ATT-21 | On a working day with no leave, when every check-in has a check-out: with worked minutes `W`, the shift's shortfall allowance `A`, full-day hours `F` and half-day minimum `H` (all in minutes), the status is **Present** if `W + A ≥ F`, otherwise **Half day** if `W + A ≥ H`, otherwise **Absent**. The allowance is used only in this comparison (SHF-04); the hours shown are `W`. |
| ATT-22 | When the last punch of a day is a check-in, the status is **Incomplete**, whatever the hours of earlier pairs. It is shown as "Checked in" while the date is the person's current work date, and as "Incomplete" afterwards. An Incomplete day counts as neither present nor absent (ATT-31) until a correction or an Admin edit closes it. Nothing closes it automatically. |
| ATT-23 | A working day with no punches is **Absent** once it is before the person's current work date. On the current work date itself it is "Not checked in": shown, but not counted. Future dates have no status. |
| ATT-24 | The status of a date follows this order; the first rule that applies wins. (0) The date is outside the person's employment, or no shift is in force: the date is not part of their attendance at all. (1) The date is a holiday (SHF-33): **Holiday**. (2) The person has approved leave on the date: both halves (from one request or two) give **Leave**; only a morning or only an afternoon gives **Half-day leave**, and the other half is judged by ATT-27. (3) The date is not a working day of the shift: **Weekend**. (4) Otherwise: ATT-21, ATT-22 or ATT-23. Waiting leave changes nothing. |
| ATT-25 | A Holiday or Weekend date that has punches shows the hours worked beside its label, and a Holiday also shows the holiday's name and multiplier: "Christmas · 6 h × 2.00" (SHF-40). Its status stays Holiday or Weekend. |
| ATT-26 | Each status carries an **expected** value and an **attended** value used by the percentage (ATT-31): |

| Status | Expected | Attended |
|---|---|---|
| Present | 1 | 1 |
| Half day | 1 | 0.5 |
| Absent | 1 | 0 |
| Incomplete, or "Not checked in" on the current work date | 0 | 0 |
| Leave (full day) | 0 | 0 |
| Half-day leave, other half worked (ATT-27) | 0.5 | 0.5 |
| Half-day leave, other half absent | 0.5 | 0 |
| Half-day leave, other half Incomplete or still on the current work date | 0 | 0 |
| Holiday, with or without hours | 0 | 0 |
| Weekend, with or without hours | 0 | 0 |

| ID | Requirement |
|---|---|
| ATT-27 | On a Half-day leave date, the half not on leave counts as worked when all punches are closed and `W + A ≥ H` (half-day minimum), and as absent otherwise once the date is before the current work date. An open check-in makes it Incomplete, as in ATT-22. The label reads "Half-day leave (morning) · worked 4 h 05 min" or "Half-day leave (afternoon) · absent". |

Worked examples (ATT-21), shift 09:00–17:00 with `F` = 8 h 00, `H` = 4 h 00, `A` = 15 min:

| Punches | `W` | `W + A` | Status |
|---|---|---|---|
| 09:02–17:00 | 7 h 58 | 8 h 13 | Present |
| 08:58–12:31, 13:15–17:20 | 7 h 38 | 7 h 53 | Half day (below 8 h 00, at least 4 h 00) |
| 09:00–12:50 | 3 h 50 | 4 h 05 | Half day |
| 09:00–12:40 | 3 h 40 | 3 h 55 | Absent, shown with 3 h 40 worked |
| 09:00–12:00, 13:00– (no check-out), on a past date | 3 h 00 | — | Incomplete |

## Attendance percentage and summary

| ID | Requirement |
|---|---|
| ATT-30 | A summary covers the dates of a range (ATT-60) that are before the person's current work date. The current work date is shown live but is not in the summary, because a day still in progress would count as Absent or Half day. |
| ATT-31 | **Attendance percentage** = (sum of attended values) ÷ (sum of expected values) × 100, rounded to one decimal place, half away from zero. A half day therefore counts 0.5, and days of approved leave, holidays, weekends and Incomplete days are not expected days. When the sum of expected values is 0 the percentage is not shown ("—"); it is never shown as 0 % or 100 % in that case. |
| ATT-32 | The summary also shows: the number of days per status; total worked time (all dates, including holidays and weekends); average worked time per day = total worked time ÷ number of dates with worked time above zero, rounded down to the minute; the number of holidays with hours worked. |

Worked example (ATT-31). November 2026 for Omar, Monday-to-Friday shift, summary requested on 2026-12-06. November has 21 weekdays. Thursday 26 November is a holiday. Omar has approved full-day leave on 9 and 10 November and a morning half-day on 18 November, on whose afternoon he worked 4 h 20 (half-day minimum 4 h). Of the remaining 17 working days he was Present on 15, Half day on 1 and Absent on 1. Expected = 15 + 1 + 1 (17 working days without leave) + 0.5 (18 November) = 17.5. Attended = 15 + 0.5 + 0 + 0.5 = 16. Percentage = 16 ÷ 17.5 × 100 = 91.43, shown as 91.4 %. Had he forgotten to check out on one of the 15 Present days, that day would be Incomplete: expected 16.5, attended 15, percentage 90.9 %.

## Admin edits and "mark full day"

| ID | Requirement |
|---|---|
| ATT-40 | An **Admin** may add a punch (type, local date and time), change a punch's time, or remove a punch, for any person except themself, on a work date on or before today. Every edit requires a reason (5–500 characters). The resulting day must satisfy ATT-02 (employment, shift, no check-in on approved full-day leave), ATT-05 and ATT-06; otherwise the edit is refused and nothing changes. Edited or added punches get source `Admin` and the Admin as the recorder. An Admin fixes their own attendance by filing a correction like anyone else (ATT-50), so that nobody changes their own record unchecked. |
| ATT-41 | Each Admin edit writes one audit event with the reason and the punches before and after. The manager of the person cannot edit punches; they decide corrections. |
| ATT-42 | **"Mark full day"** (Admin) takes a date (default today; not after today), a list of people and the option "Replace existing punches" (default off). For each person, it writes a check-in at the shift's start time on that date and a check-out after the shift's full-day hours, both with source `FullDay`. A person is skipped, with the reason given back, when: it is the Admin themself; the date is outside their employment; no shift is in force; the date is a holiday or not a working day of their shift; they have approved leave (full or half) on the date; the computed check-out is later than now (the day is not over yet); or the day already has punches and "Replace existing punches" is off. With the option on, the existing punches are removed and listed in that person's audit event. |
| ATT-43 | "Mark full day" validates every chosen person first, then writes all people who are not skipped in one transaction, then reports per person "marked" or "skipped: <reason>". What it reports is exactly what was stored. |

Worked example (ATT-42). On Tuesday 2026-12-08 at 18:30 an Admin marks Monday 2026-12-07 for Ana (09:00–17:00, 8 h), Ben (overnight 22:00–06:00, 8 h) and Chen (on approved leave that Monday). Ana gets 09:00 and 17:00 on Monday. Ben gets 22:00 Monday and 06:00 Tuesday, both on work date Monday. Chen is skipped ("approved leave on this date"). The response lists two marked and one skipped, and only Ana's and Ben's punches exist.

## Attendance corrections

| ID | Requirement |
|---|---|
| ATT-50 | **Self** files a correction for one of their own work dates: one proposed check-in and one proposed check-out, each given as a local date and time, and a reason (5–500 characters). Worked time after approval is the span between them, so a person who took an unrecorded break proposes the times that reflect the hours they actually want counted. Nobody files a correction for someone else; an Admin uses an edit (ATT-40). |
| ATT-51 | A correction is refused at filing when: the work date is after today or outside the person's employment; no shift is in force on it; the person has approved full-day leave on it (409, `leave_day`); the proposed check-out is not after the proposed check-in; either proposed instant is later than now; or either proposed instant's work date (SHF-10) is not the requested date (422 naming the field). For an overnight shift this allows a check-out on the next calendar date, because its work date is still the requested one. |
| ATT-52 | A person has at most one Waiting correction per work date (unique index over Waiting corrections). After a correction for that date was approved or rejected, a new one may be filed. |
| ATT-53 | Filing a correction writes nothing to attendance. The request shows the day's current punches beside the proposed ones, so that the approver compares them. |
| ATT-54 | A correction's states: |

| From | Action | To | Who | Effect |
|---|---|---|---|---|
| — | File | Waiting | self | Notifies the approvers ([notifications.md](notifications.md)). |
| Waiting | Approve | Approved | manager of the person, or Admin; never the requester | ATT-55. |
| Waiting | Reject | Rejected | manager of the person, or Admin; never the requester | Requires a note (1–500). Attendance is unchanged. |
| Waiting | Withdraw | (removed) | self | The correction is deleted, as X-41 says. |
| Approved, Rejected | — | — | — | Final. A further change needs a new correction. |

| ID | Requirement |
|---|---|
| ATT-55 | Approval runs in one transaction: it checks again that the person is employed on the date, has a shift in force and has no approved full-day leave on it; removes every existing punch of that work date; inserts the proposed punches with source `Correction`; creates the attendance day if there was none; and writes the approval's audit event containing the removed punches (time and source) and the inserted ones. The corrected times replace the originals: no punch is kept as "superseded". The day's status is whatever the day calculator gives for the new punches (ATT-20); a status is never requested or set. If a check fails, approval is refused (409, `code` `correction_conflict`, with the reason) and the correction stays Waiting. |
| ATT-56 | A decision is a conditional update on the Waiting state (X-43). Who may decide is computed at the moment of the decision ([01-product.md](../01-product.md) PROD-13). When no one is an eligible decider, the correction is approved automatically under [cross-cutting.md](cross-cutting.md) X-47. |
| ATT-57 | Self sees their own corrections; the manager of the person sees their direct reports' corrections in My team; Admins see all. A Waiting correction shows who may decide it. |

Worked example (ATT-55). On Wednesday Kofi files a correction for Tuesday, whose only punch is a check-in at 09:04, so the day is Incomplete: proposed check-in 09:04, check-out 17:10, reason "Forgot to check out". His team lead approves on Thursday. The 09:04 check-in is removed; two punches with source `Correction` are inserted; the audit event lists "removed: check-in 09:04 (Self)" and the two new punches. Tuesday now has 8 h 06 min worked; with an 8 h full day it is Present.

## Leave and attendance on the same day

| ID | Requirement |
|---|---|
| ATT-70 | A full day of approved leave (both halves approved, from one request or two) and punches never coexist. A check-in, an Admin-added check-in, a correction or "mark full day" on a date with approved full-day leave is refused (409, `leave_day`) with the message "This day is approved leave. Cancel the leave first." Leave is not approved for a full day that has punches ([leave.md](leave.md) LEAVE-55). |
| ATT-71 | Half-day leave and work on the other half of the same date is normal and allowed; the day is labelled by ATT-27. |
| ATT-72 | Waiting leave does not block a check-in. If the person checks in on a date of their Waiting full-day leave, that leave cannot be approved until the punches are gone (LEAVE-55). |

## Views and reports

| ID | Requirement |
|---|---|
| ATT-60 | Every attendance range for a person is clamped to their employment: from the later of the requested start and the joining date, to the earliest of the requested end, the end date and today. After a reactivation the joining date is the new one, so the earlier period is not shown (its records stay stored). Dates on which no shift is in force are left out, not shown as absent. A requested range longer than 366 days or with its start after its end is refused (400). The default range is the 30 days ending today. |
| ATT-61 | **My attendance** (self): the check-in button showing the next action ("Check in" or "Check out", or a note on an approved full-day leave day), today's punches and worked time (shown as 0 min before the first check-in too, so the button keeps its place when it is pressed), the days of the chosen month with their labels, the summary (ATT-30 to ATT-32) and the person's corrections. |
| ATT-62 | **My team** (manager of the person, for each direct report): today's state ("Checked in at 09:02", "Checked out, 7 h 50 min", "On leave", "Holiday", "Not checked in"), the days of a chosen range, the summary, and Waiting corrections to decide. |
| ATT-63 | **Organization attendance** (Admin): every person whose employment overlaps the range, whether or not they have a department, filterable by company, department and person, paged by person (X-20, default 25), with each person's summary and drill-down to their days. One page is computed with a fixed number of queries (people of the page, their shift changes, holidays, approved leave days and punches in the range), never one query per person or per day. A person without a shift in the range appears with no days and an empty summary; it is not an error. |

## Edge cases

| Case | Expected result |
|---|---|
| A check-out at 23:55 local on 31 December on a 09:00–17:00 shift. | Work date 31 December (that day's duty period ended 6 h 55 min earlier; the next one starts 9 h 05 min later). The day belongs to December and to the old year in every summary. |
| An overnight shift 22:00–06:00; check-in at 22:00 on 31 March, check-out at 06:00 on 1 April. | Both punches belong to 31 March; March's summary has 8 h for that night, April's has none. |
| A Monday-to-Friday person checks in on Saturday. | Allowed; Saturday is "Weekend · 5 h". Not counted in the percentage. |
| A person checks in on a date of approved half-day leave (morning). | Allowed; ATT-27 labels the day. |
| The joining date is 2026-11-18 and the report asks for November. | The range starts on 18 November. 1–17 November are not shown and not absent. |
| The end date is 2026-11-20 and the report asks for November. | The range ends on 20 November; 21–30 November are not shown and not absent. |
| A shift change on 2026-11-16 from a Sunday-to-Thursday shift to Monday-to-Friday. | Up to 15 November the weekend is Friday and Saturday; from 16 November it is Saturday and Sunday. Each date uses its own shift. |
| A holiday is added on a date where the person was marked Absent. | The date becomes Holiday from that moment, in every view, because statuses are computed on read. |
| A correction is filed for a date that is later approved as full-day leave, then the correction is approved. | Approval of the correction is refused (`correction_conflict`, "approved leave on this date"); the approver rejects it. |
| A person is suspended while checked in. | The day stays as it is (Incomplete after the date passes). They cannot sign in to check out; an Admin edit or, after restore, a correction closes it. |
| Two check-in requests from the same person arrive at once. | One succeeds; the other is refused with `already_checked_in` (the sequence check and the insert are in one transaction, and the unique day index prevents a second day). |
| A day whose only punch is a check-out (after an Admin removed the check-in). | Not possible: the removal is refused by ATT-05. |

## What a demo visitor must see working

- As the contributor: checking in and out with the time taken from the server (the button shows "Check out" after checking in); their own month with Present, Half day, a Leave day, a Half-day leave day, a Holiday, Weekends and one seeded Incomplete day; the percentage computed as ATT-31; the seeded correction C1 for the Incomplete day, waiting for the team lead; filing a new correction for another day.
- As the team lead: today's state of each of their four or so reports; the contributor's seeded correction C1 (and any the visitor filed) waiting for them, and approving it, after which the day shows the new punches and a new status; the approval's history listing the removed punch.
- As the HR Admin: Organization attendance for all people, paged, filterable by company and department, including people without a department; an Admin edit with a reason and its audit entry; "mark full day" for several people with one skipped and the reason shown; a seeded "Holiday · 6 h × 1.50" day; and the refusal of a check-in on an approved full-day leave day, shown with #27 Jonas's L5 (an Admin edit adding a check-in for him on T is refused with `leave_day`).

## Open points

- None.
