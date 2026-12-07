import type { Status } from "@/components/shared/status-tones";
import type {
  AttendanceStatus,
  DayOfWeek,
  NullableOfFullDaySkipReason,
  TodayResponse,
} from "@/lib/api/generated/model";
import { formatHours } from "@/lib/format";

// Pure helpers for the attendance pages: the month a range covers, the words of a state and the
// labels of the API's enums. The API decides every status; these only name what it sent.

/** The first and last date (`YYYY-MM-DD`) of the month that holds `date`. */
export function monthRange(date: string): { from: string; to: string } {
  const [year, month] = date.split("-").map(Number);
  const last = new Date(Date.UTC(year, month, 0)).getUTCDate();
  const mm = String(month).padStart(2, "0");
  return { from: `${year}-${mm}-01`, to: `${year}-${mm}-${String(last).padStart(2, "0")}` };
}

/** The first date of the month `delta` months from the one that holds `date`. */
export function shiftMonth(date: string, delta: number): string {
  const [year, month] = date.split("-").map(Number);
  const moved = new Date(Date.UTC(year, month - 1 + delta, 1));
  return moved.toISOString().slice(0, 10);
}

/** "March 2027" for the month that holds `date`. */
export function monthLabel(date: string): string {
  const [year, month] = date.split("-").map(Number);
  return new Intl.DateTimeFormat("en", { month: "long", year: "numeric", timeZone: "UTC" }).format(
    new Date(Date.UTC(year, month - 1, 1)),
  );
}

/** Every attendance status has a row in the status table (UI-25). */
export const dayStatus = {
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
  const isRun = indexes.length > 2 && indexes.every((n, i) => i === 0 || n === indexes[i - 1] + 1);
  if (isRun) {
    return `${dayNames[ordered[0]]}–${dayNames[ordered.at(-1) ?? ordered[0]]}`;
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
  const [h, m] = localTime.split(":").map(Number);
  const nextDay = localDate > workDate ? 24 * 60 : 0;
  return Math.min(100, ((nextDay + h * 60 + m) / (24 * 60)) * 100);
}
