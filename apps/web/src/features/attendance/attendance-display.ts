import type { Status } from "@/components/shared/status-tones";
import type {
  AttendanceStatus,
  CurrentShiftResponse,
  DayOfWeek,
  DayResponse,
  NullableOfFullDaySkipReason,
  PunchResponse,
  TodayResponse,
} from "@/lib/api/generated/model";
import { formatHours } from "@/lib/format";

// Pure helpers for the attendance pages: the month a range covers, the words of a state and the
// labels of the API's enums. The API decides every status; these only name what it sent.

/** The year and month (1–12) of a `YYYY-MM-DD` date. */
function yearMonth(date: string): { year: number; month: number } {
  return { year: Number(date.slice(0, 4)), month: Number(date.slice(5, 7)) };
}

/** The first and last date (`YYYY-MM-DD`) of the month that holds `date`. */
export function monthRange(date: string): { from: string; to: string } {
  const { year, month } = yearMonth(date);
  const last = new Date(Date.UTC(year, month, 0)).getUTCDate();
  const mm = String(month).padStart(2, "0");
  return { from: `${year}-${mm}-01`, to: `${year}-${mm}-${String(last).padStart(2, "0")}` };
}

/** The first date of the month `delta` months from the one that holds `date`. */
export function shiftMonth(date: string, delta: number): string {
  const { year, month } = yearMonth(date);
  const moved = new Date(Date.UTC(year, month - 1 + delta, 1));
  return moved.toISOString().slice(0, 10);
}

/** How many years back the month card's year list reaches. */
const yearsBack = 10;

const monthName = new Intl.DateTimeFormat("en", { month: "long", timeZone: "UTC" });

/**
 * The choices of the month card's month and year selects (UI-58): every year from ten back to
 * this one (and the shown year, if older), and the months of the shown year, which stop at this
 * month in this year, because there is nothing to show after it.
 */
export function monthChoices(
  shown: string,
  current: string,
): { years: { value: string; label: string }[]; months: { value: string; label: string }[] } {
  const shownYear = Number(shown.slice(0, 4));
  const currentYear = Number(current.slice(0, 4));
  const first = Math.min(shownYear, currentYear - yearsBack);
  const years = Array.from({ length: currentYear - first + 1 }, (_, index) => {
    const year = String(first + index);
    return { value: year, label: year };
  });
  const last = shownYear === currentYear ? Number(current.slice(5, 7)) : 12;
  const months = Array.from({ length: last }, (_, index) => ({
    value: String(index + 1).padStart(2, "0"),
    label: monthName.format(new Date(Date.UTC(2026, index, 1))),
  }));
  return { years, months };
}

/** "2027-03" for a chosen year and month, never after the current month (`YYYY-MM`). */
export function chosenMonth(year: string, month: string, current: string): string {
  const chosen = `${year}-${month}`;
  return chosen > current ? current : chosen;
}

/** "March 2027" for the month that holds `date`. */
export function monthLabel(date: string): string {
  const { year, month } = yearMonth(date);
  return new Intl.DateTimeFormat("en", { month: "long", year: "numeric", timeZone: "UTC" }).format(
    new Date(Date.UTC(year, month - 1, 1)),
  );
}

/** Every attendance status has a row in the status table (UI-25). */
const dayStatus = {
  present: "present",
  halfDay: "halfDay",
  absent: "absent",
  incomplete: "incomplete",
  notCheckedIn: "notCheckedIn",
  leave: "leave",
  halfDayLeave: "halfDayLeave",
  holiday: "holiday",
  weekend: "weekend",
} as const satisfies Record<AttendanceStatus, Status>;

/**
 * A day's status label (ATT-22): an Incomplete day reads "Checked in" while it is the person's
 * current work date, because the check-in is still running.
 */
export function dayBadge(day: Pick<DayResponse, "status" | "isCurrentWorkDate">): Status {
  return day.isCurrentWorkDate && day.status === "incomplete" ? "checkedIn" : dayStatus[day.status];
}

/**
 * The rest of a Half-day leave label (ATT-27): which half is leave, then how the other half went,
 * as in "Half-day leave (morning) · worked 4 h 5 min". Null on any other day.
 */
export function halfDayText(
  day: Pick<DayResponse, "leaveHalf" | "otherHalf" | "workedMinutes" | "isCurrentWorkDate">,
): string | null {
  if (day.leaveHalf === null) {
    return null;
  }
  const worked = `worked ${formatHours(day.workedMinutes)}`;
  const other =
    day.otherHalf === null
      ? null
      : {
          worked,
          absent: "absent",
          incomplete: day.isCurrentWorkDate ? "checked in" : "incomplete",
          pending: day.workedMinutes > 0 ? worked : "not checked in",
        }[day.otherHalf];
  return other === null ? `(${day.leaveHalf})` : `(${day.leaveHalf}) · ${other}`;
}

/**
 * Today's state in words (ATT-62): "Checked in at 9:02 AM", "Checked out, 7 h 50 min",
 * "On leave", "Holiday", "Not checked in". `time` formats an instant in the organization's zone.
 */
export function todayText(today: TodayResponse, time: (instant: string) => string): string {
  const last = today.punches.at(-1);
  switch (today.state) {
    case "checkedIn":
      return last === undefined ? "Checked in" : `Checked in at ${time(last.occurredAt)}`;
    case "checkedOut":
      return `Checked out, ${formatHours(today.workedMinutes)}`;
    case "onLeave":
      return "On leave";
    case "holiday":
      return today.holiday === null ? "Holiday" : `Holiday: ${today.holiday.name}`;
    case "weekend":
      return "Day off";
    case "notScheduled":
      return "No shift today";
    case "notCheckedIn":
    default:
      return "Not checked in";
  }
}

type SkipReason = NonNullable<NullableOfFullDaySkipReason>;

const skipReasons: Record<SkipReason, string> = {
  self: "Your own record",
  outsideEmployment: "Not employed on this date",
  noShift: "No shift on this date",
  holiday: "Holiday",
  notWorkingDay: "Not a working day of the shift",
  leave: "On approved leave",
  notOver: "The day is not over yet",
  hasPunches: "Already has check-ins",
};

/** Why "mark full day" skipped a person (ATT-42). */
export function skipReasonText(reason: SkipReason): string {
  return skipReasons[reason];
}

const dayNames: Record<DayOfWeek, string> = {
  sunday: "Sun",
  monday: "Mon",
  tuesday: "Tue",
  wednesday: "Wed",
  thursday: "Thu",
  friday: "Fri",
  saturday: "Sat",
};

/** The week in order from Monday, as the shift form shows it. */
export const weekFromMonday: DayOfWeek[] = [
  "monday",
  "tuesday",
  "wednesday",
  "thursday",
  "friday",
  "saturday",
  "sunday",
];

/** "Mon–Fri" for a run of days, otherwise the short names: "Sun, Tue, Thu". */
export function workingDaysText(days: DayOfWeek[]): string {
  const ordered = weekFromMonday.filter((d) => days.includes(d));
  const indexes = ordered.map((d) => weekFromMonday.indexOf(d));
  const isRun =
    indexes.length > 2 && indexes.every((n, i) => i === 0 || n === (indexes[i - 1] ?? -2) + 1);
  const first = ordered[0];
  const last = ordered.at(-1);
  if (isRun && first !== undefined && last !== undefined) {
    return `${dayNames[first]}–${dayNames[last]}`;
  }
  return ordered.map((d) => dayNames[d]).join(", ");
}

/** "09:00" from the API's "09:00:00". */
export function shortTime(value: string): string {
  return value.slice(0, 5);
}

/** "91.4 %", or a dash when nothing was expected (ATT-31). */
export function percentageText(percentage: number | null): string {
  return percentage === null ? "–" : `${percentage.toFixed(1)} %`;
}

/** Today's date (`YYYY-MM-DD`) in the organization's time zone, the default month to show. */
export function zoneToday(timeZone: string, now: Date = new Date()): string {
  return new Intl.DateTimeFormat("en-CA", {
    timeZone,
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).format(now);
}

/** The month of a `?month=2027-03` parameter as a date range, or today's month when absent. */
export function monthParamRange(month: string | null, today: string): { from: string; to: string } {
  const valid = month !== null && /^\d{4}-(0[1-9]|1[0-2])$/.test(month);
  return monthRange(valid ? `${month}-01` : today);
}

/** Where a punch falls on a 24-hour line, as a percentage from the start of the work date. */
export function timelineOffset(workDate: string, localDate: string, localTime: string): number {
  const minutes = Number(localTime.slice(0, 2)) * 60 + Number(localTime.slice(3, 5));
  const nextDay = localDate > workDate ? 24 * 60 : 0;
  return Math.min(100, ((nextDay + minutes) / (24 * 60)) * 100);
}

/** The whole minutes from a check-in to its check-out. */
export function intervalMinutes(start: PunchResponse, end: PunchResponse): number {
  return Math.floor((Date.parse(end.occurredAt) - Date.parse(start.occurredAt)) / 60_000);
}

/**
 * The worked intervals of a day's punches for its timeline: each check-in with the check-out after
 * it; an open check-in (an Incomplete or running day) has no end.
 */
export function punchIntervals(punches: PunchResponse[]) {
  const result: { start: PunchResponse; end: PunchResponse | null }[] = [];
  for (const punch of punches) {
    const open = result.at(-1);
    if (punch.kind === "checkIn") {
      result.push({ start: punch, end: null });
    } else if (open !== undefined && open.end === null) {
      open.end = punch;
    }
  }
  return result;
}

const weekdayFormat = new Intl.DateTimeFormat("en", { weekday: "long", timeZone: "UTC" });

/** "Monday" for a `YYYY-MM-DD` date. */
export function weekdayName(date: string): string {
  return weekdayFormat.format(new Date(`${date}T00:00:00Z`));
}

/**
 * The shift's day a worked time is read against in the day dialog (UI-58): the full day of the
 * shift in force, or its half day on a half-day leave. Null on a day the shift does not cover
 * (before it started, a weekend, a holiday, full-day leave). It is a reference to read the hours
 * by; the status still comes only from the API.
 */
export function dayReference(
  day: Pick<DayResponse, "date" | "status" | "leaveHalf">,
  shift: Pick<CurrentShiftResponse, "name" | "since" | "fullDayMinutes" | "halfDayMinutes"> | null,
): { minutes: number; text: string } | null {
  if (shift === null || day.date < shift.since) {
    return null;
  }
  if (day.leaveHalf !== null) {
    return { minutes: shift.halfDayMinutes, text: `a half day on ${shift.name}` };
  }
  const working: DayResponse["status"][] = [
    "present",
    "halfDay",
    "absent",
    "incomplete",
    "notCheckedIn",
  ];
  return working.includes(day.status)
    ? { minutes: shift.fullDayMinutes, text: `a full day on ${shift.name}` }
    : null;
}
