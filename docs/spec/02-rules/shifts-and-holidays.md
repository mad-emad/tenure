# Shifts and holidays

This chapter holds the business rules for shifts (working times, working days, the thresholds that decide a full day or a half day, and the shortfall allowance), how a shift is assigned to a person over time, overnight shifts and the work date they produce, holiday sets, and work on a holiday. Read it if you build shifts, holiday sets or shift assignment, and before building attendance or leave, which both depend on the two functions defined here: **the shift in force on a date** and **the holiday on a date**.

Related chapters: how a day's status is computed from punches in [attendance.md](attendance.md); how leave days are counted in [leave.md](leave.md); the person's lifecycle in [people.md](people.md); dates and the organization's time zone in [cross-cutting.md](cross-cutting.md) (X-01 to X-08); deletion in X-30 to X-34; the eight selectable colours in [10-interface.md](../10-interface.md); the schema in [03-data-model.md](../03-data-model.md).

## What this module is for

A **shift** says when a person is expected to work and how many hours make a full day or a half day. Each person has exactly one shift in force on any date of their employment; the shift's **working days** decide their weekend, and the **holiday sets** linked to the shift decide their public holidays. Attendance labels each day from these facts, and leave counts only working days that are not holidays.

Out of scope: lateness and leaving early (no "late" or "left early" mark exists), break rules, a payable-hours figure or a cap on payable hours, rotating rosters, two shifts on one day, an organization-wide working week, and holiday calendars of real countries in the demo.

## Entities in plain words

- **Shift**: name, description, colour, start time, end time, full-day hours, half-day minimum, shortfall allowance, working days, and the holiday sets linked to it.
- **Shift change** (the assignment): "from this date, this person works this shift". A person's shift history is the list of their shift changes; each lasts until the day before the next one.
- **Holiday set**: a named list of dated, named holidays with a pay multiplier, linked to any number of shifts.
- **Holiday**: one date with a name, inside one holiday set.

## Shifts

| ID | Requirement |
|---|---|
| SHF-01 | A shift has: **name** (required, 1–100, unique within the Organization, case-insensitive after trimming, X-82); description (0–500); **colour** (one of the eight selectable colours); **start time** and **end time** (local times of day `HH:mm`, read in the Organization's time zone, X-05); **full-day hours**; **half-day minimum**; **shortfall allowance**; **working days**; linked **holiday sets** (zero or more). |
| SHF-02 | An end time earlier than the start time means the shift crosses midnight (an **overnight shift**): it starts on one date and ends on the next. An end time equal to the start time is refused as a field error (400 `validation_failed`), because a 0- or 24-hour duty period has no meaning. The **duty period** of a shift instance that starts on date `d` runs from `d` at the start time to the end time on `d` (or on `d + 1` for an overnight shift). |
| SHF-03 | **Full-day hours** is the number of hours worked that makes a full day: from 0:30 to 24:00, entered as hours and minutes and stored as whole minutes. **Half-day minimum** is the number of hours worked that makes a half day: more than 0:00 and not more than the full-day hours, stored as whole minutes. Neither has to equal the length of the duty period (a 09:00–18:00 shift with an unpaid hour of lunch has full-day hours of 8:00). |
| SHF-04 | The **shortfall allowance** is a number of minutes from 0 to 180 (default 0), and less than the full-day hours. It is added to the hours actually worked only when deciding between full day, half day and absent ([attendance.md](attendance.md) ATT-21). It never changes the stored or displayed hours, and it has nothing to do with arrival time. The interface calls it "Shortfall allowance" with the help text "Minutes a person may fall short of the full-day or half-day hours and still be counted as a full or half day." |
| SHF-05 | **Working days** are a set of weekdays (Monday to Sunday) with at least one day; a new shift starts as Monday to Friday. The weekdays not in the set are that shift's **weekend**. Whether a date is a working day is decided by the weekday of the date on which a shift instance **starts**: an overnight Monday-to-Friday shift works the nights that start Monday to Friday, including the Friday night that ends on Saturday morning. |
| SHF-06 | A shift has no "maximum payable hours", no payable-hours figure and no late-arrival grace. Hours worked are always the real hours ([attendance.md](attendance.md)). |
| SHF-07 | Only an **Admin** creates, edits and deletes shifts. **Self** sees their own shift history and current shift (times, working days, holidays); the **manager of the person** and **Admins** see the person's current shift. The shift list with the number of people currently on each shift is Admin-only. |
| SHF-08 | A day's attendance label and a leave request's working days are computed from the shift **as it is now** whenever they are read ([attendance.md](attendance.md) ATT-20, [leave.md](leave.md) LEAVE-41). Editing a shift's times, thresholds, working days or holiday links therefore changes the labels of past days under that shift too. The shift form says so: "Changes apply to every day on this shift, including past days. To change the rules from a date onward, create a new shift and assign it from that date." |
| SHF-09 | A shift is **in use**, and its deletion is refused (X-32), while any shift change of any person (past, current or future) names it. |

## Overnight shifts and the work date

Every check-in and check-out belongs to one **work date**: the date on which the shift instance it belongs to started. This keeps a night shift on the day it began and lets a late check-out land on the right day.

| ID | Requirement |
|---|---|
| SHF-10 | The **work date of an instant** for a person is computed by one function, used by check-in, check-out, admin edits, attendance corrections and "mark full day": take the instant's local date `D` and time in the Organization's time zone. Consider the shift instances starting on `D − 1`, `D` and `D + 1`, each using the shift in force on its own start date (SHF-21); skip a date with no shift in force. For each instance measure the distance from the instant to its duty period (zero when the instant lies inside it). The work date is the start date of the closest instance; on a tie, the earlier one. If no instance exists, the work date is `D`. |
| SHF-11 | The work date is computed on the server from the server's clock or from the instant being stored, never taken from the client. Durations are measured between instants, so a duty period that spans a daylight-saving change counts the real elapsed time ([attendance.md](attendance.md) ATT-12). Local times that do not exist on a date (the hour skipped when clocks go forward) are resolved by moving forward by the gap; local times that occur twice (clocks go back) use the earlier occurrence. |

Worked examples (Organization time zone `Europe/Lisbon`, no daylight-saving change on these dates):

- **Day shift 09:00–17:00.** A check-out at Tuesday 00:40: Monday's duty period ended 7 h 40 min earlier; Tuesday's starts in 8 h 20 min. The work date is Monday. A check-in at Tuesday 01:10: 8 h 10 min after Monday's, 7 h 50 min before Tuesday's, so Tuesday. (The change-over point is 01:00, half-way through the 16 hours off duty.)
- **Overnight shift 22:00–06:00.** A check-in at Monday 21:50 is 10 minutes before Monday's instance: Monday. A check-out at Tuesday 06:20 is 20 minutes after Monday's instance (which ended Tuesday 06:00) and 15 h 40 min before Tuesday's: Monday. A punch at Tuesday 13:30 is 7 h 30 min after Monday's instance and 8 h 30 min before Tuesday's: Monday. A punch at Tuesday 14:30 is Tuesday.
- **Shift change.** Monday is the last day on the overnight shift 22:00–06:00; from Tuesday the person is on 09:00–17:00. A check-in at Tuesday 08:30 is 2 h 30 min after Monday's instance and 30 minutes before Tuesday's: Tuesday. A punch at Tuesday 05:00 is inside Monday's duty period: Monday.

## Shift assignment over time

| ID | Requirement |
|---|---|
| SHF-20 | A person's shift history is a list of **shift changes**, each "shift S from date F". At most one change per person per date (unique index on person and date). A change lasts until the day before the next change; the last one lasts for as long as the person is employed. Two shifts can therefore never be in force for one person on one date, by construction, with no overlap check to forget. |
| SHF-21 | **The shift in force** for a person on date `d` is the shift of the change with the latest date on or before `d`; there is none before the earliest change, and none after the person's end date. One function computes it (and one batch form of it for a date range), and every module uses that function: check-in, attendance reports, corrections, "mark full day", leave counting and holiday resolution. |
| SHF-22 | "Change shift" (Admin) takes one or more people, a shift and a date `F`. For each person it adds the change "S from F"; if the person already has a change on `F`, that change's shift is replaced. `F` may be in the past, today or the future, but not before the person's joining date and not after their end date (422 `outside_employment`). The previous shift is thereby ended on `F − 1`. One audit event per person records the change. |
| SHF-23 | "Change shift" may select people by name, or by everyone currently in a department or a company whose employment has not ended. The selection is expanded once, when the Admin confirms, and all changes are written in one transaction. People who join the department later are not affected; they received a shift when they were created (SHF-24). |
| SHF-24 | Every person always has a shift change dated on or before their joining date: "Add person", "Hire" and import create one from the joining date ([people.md](people.md) PPL-30), and "Reactivate" creates one from the new joining date. When the joining date is moved to a date before the earliest change, the earliest change moves to the new joining date in the same transaction. |
| SHF-25 | An **Admin** may delete any shift change except the person's earliest one (which would leave days of employment without a shift). Deleting a change extends the previous shift over its dates. The earliest change's shift can be replaced by "Change shift" on the same date. |
| SHF-27 | When a person's employment is ended ("End employment" or an approved exit), their shift changes dated after the end date are deleted in the same transaction ([exits.md](exits.md) EXIT-23); the change in force on the end date simply stops applying after it (SHF-21). "Reactivate" adds a new change from the new joining date (SHF-24). |
| SHF-26 | The person's shift history is shown as a list of periods: shift name, from, to (the day before the next change, or "ongoing"), with "current" marking the period containing today. |

Worked example (SHF-21, SHF-22). Lina joined on 2026-01-05 with "Standard" (Mon–Fri 09:00–17:00) from 2026-01-05. On 2026-03-10 an Admin changes her to "Early" from 2026-03-16, and later to "Standard" again from 2026-04-06. Her history shows Standard 2026-01-05 → 2026-03-15, Early 2026-03-16 → 2026-04-05, Standard 2026-04-06 → ongoing. The shift in force on 2026-03-20 is Early; on 2026-04-06 it is Standard. If the Admin deletes the 2026-04-06 change, Early runs on from 2026-03-16 with no end.

## Holiday sets

| ID | Requirement |
|---|---|
| SHF-30 | A holiday set has: **name** (required, 1–100, unique within the Organization, case-insensitive after trimming); description (0–500); **pay multiplier** (from 1.00 to 10.00, two decimals, default 1.00); and a list of **holidays**, each a date and a name (1–100). A date appears at most once in a set (unique index on set and date). |
| SHF-31 | A holiday set is linked to any number of shifts, and a shift to any number of holiday sets. The links are edited from either side. |
| SHF-32 | Saving a holiday set saves its whole holiday list at once (dates added, renamed and removed) in one transaction, with one audit event listing the dates added and removed. |
| SHF-33 | **The holiday** for a person on date `d` is found by one function: the holidays dated `d` in the sets linked to the shift in force on `d` (SHF-21). If none, `d` is not a holiday for that person. If several sets name `d`, the one with the highest multiplier wins; on equal multipliers, the set whose name sorts first. The function returns the holiday's name and that multiplier. A shift change mid-month therefore switches the person to the other shift's holidays from the change date, and never mixes them on one date. |
| SHF-34 | A holiday set is **in use**, and its deletion is refused (X-32), while it is linked to any shift; unlinking first is the way to retire it. Its holidays are parts of the set and are removed with it. |
| SHF-35 | Only an **Admin** creates, edits, links and deletes holiday sets. **Self** sees the holidays that apply to them for this year and next year (from their shift history); the **manager of the person** sees the same for their direct reports in the team calendar. |
| SHF-36 | Adding or removing a holiday changes, from the moment it is saved, the labels of the days it touches (including past days, SHF-08) and the cost of leave days on that date ([leave.md](leave.md) LEAVE-41). |

Worked example (SHF-33). Shift "Standard" is linked to "Company holidays" (multiplier 1.50, contains 2026-12-25 "Christmas Day") and "Lisbon office" (multiplier 2.00, contains 2026-12-25 "Christmas" and 2026-06-13 "St Anthony's Day"). For a person on Standard, 2026-12-25 is the holiday "Christmas" with multiplier 2.00; 2026-06-13 is "St Anthony's Day" with 2.00. A person on a shift linked only to "Company holidays" has 2026-12-25 "Christmas Day" with 1.50 and no holiday on 2026-06-13.

## Work on a holiday

| ID | Requirement |
|---|---|
| SHF-40 | A person may check in on a holiday. The hours stored and shown are the real hours worked; nothing multiplies or caps them. The day's label is "Holiday", and when hours were worked it shows the hours and the holiday's multiplier beside them, for example "Christmas · 6 h × 2.00" ([attendance.md](attendance.md) ATT-25). There is no separate "holiday worked" status and no payable-hours figure. |
| SHF-41 | Work on a weekend day of the person's shift is treated the same way without a multiplier: the label is "Weekend" with the hours worked beside it. |

## Edge cases

| Case | Expected result |
|---|---|
| A holiday falls on a Saturday for a Monday-to-Friday shift. | The day is labelled "Holiday" (holiday comes before weekend, [attendance.md](attendance.md) ATT-24). No working day is lost or added; nothing moves to the Monday. |
| An overnight shift 22:00–06:00 and a holiday on 2026-12-25. | The instance that starts on the night of the 25th is the holiday instance; the night of the 24th, which ends on the morning of the 25th, is an ordinary working night. |
| A person's shift changes on 2026-03-16 and they had already approved leave on 2026-03-16 to 2026-03-20. | The leave days are counted with the new shift's working days and holidays from the moment the change is saved (LEAVE-41). If a day stops being a working day it costs nothing; a day that becomes a working day was not part of the request and is not added to it. |
| A daylight-saving change during a night shift (`America/New_York`, clocks go back at 02:00 on 2026-11-01). | A 22:00 Saturday to 06:00 Sunday instance lasts 9 hours of real time; a person who checks in at 22:00 and out at 06:00 has 9 h worked. |
| An Admin deletes a holiday set still linked to one shift. | Refused (409 `in_use`, references `Shift: 1`). |
| An Admin edits "Standard" to remove Friday from its working days. | Every Friday on Standard, past and future, becomes "Weekend"; leave days on Fridays cost nothing from then on. |
| "Change shift" for a person from a date after their end date. | Refused (422). |
| A person's earliest shift change is deleted. | Refused; the Admin replaces its shift instead. |

## What a demo visitor must see working

- As the HR Admin: at least two shifts with different hours (a Monday-to-Friday day shift used by most people and a later shift used by a few) with their head-counts; the shortfall allowance on each; two holiday sets with named holidays (one shared by every shift, one with a higher multiplier linked to one shift) and dates around today; changing a person's shift from a future date and seeing the history show both periods; a deletion refused because the shift is in use.
- As the team lead and the contributor: their own current shift and the holidays that apply to them; a seeded holiday-worked day on someone's attendance showing "× multiplier" beside the hours; the team calendar showing the team's holidays.

## Open points

- None.
