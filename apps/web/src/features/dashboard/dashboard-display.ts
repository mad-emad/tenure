import type { Route } from "next";
import type {
  CelebrationKind,
  GetMyShiftHolidayItem,
  LeaveCalendarEntry,
  RequestKind,
  TeamDay,
  TeamDayStatus,
} from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { formatDayMonth } from "@/lib/format";

// What the dashboard, the employee home and My team show, as pure functions so each rule of
// 02-rules/dashboard-and-activity.md that the page applies has a unit test.

/** "Good morning" before noon, "Good afternoon" until 6 pm, then "Good evening", by the
 * organization's clock, so the home greets people by their own working day. */
export function greeting(now: Date, timeZone: string): string {
  const hour = Number(
    new Intl.DateTimeFormat("en-US", { hour: "numeric", hourCycle: "h23", timeZone }).format(now),
  );
  if (hour < 12) {
    return "Good morning";
  }
  return hour < 18 ? "Good afternoon" : "Good evening";
}

/** "Monday, December 14" for the organization's today (`YYYY-MM-DD`, a wall date). */
export function longDate(date: string): string {
  return new Intl.DateTimeFormat("en-US", {
    weekday: "long",
    month: "long",
    day: "numeric",
    timeZone: "UTC",
  }).format(new Date(`${date}T00:00:00Z`));
}

/** A calendar date (`YYYY-MM-DD`) moved by whole days; dates are wall dates, never shifted. */
export function addDays(date: string, days: number): string {
  const value = new Date(`${date}T00:00:00Z`);
  value.setUTCDate(value.getUTCDate() + days);
  return value.toISOString().slice(0, 10);
}

const statusText: Record<TeamDayStatus, string> = {
  holiday: "Holiday",
  onLeave: "On leave",
  halfDayLeave: "Half-day leave",
  weekend: "Weekend",
  checkedIn: "Checked in",
  checkedOut: "Checked out",
  notCheckedIn: "Not checked in",
};

/** Today's label of a direct report (DASH-31): "Half-day leave, morning · Checked in". */
export function teamDayText(day: TeamDay): string {
  if (day.status !== "halfDayLeave") {
    return statusText[day.status];
  }
  const half = day.leaveHalf === null ? "" : `, ${day.leaveHalf}`;
  const other = day.otherHalf === null ? "" : ` · ${statusText[day.otherHalf]}`;
  return `Half-day leave${half}${other}`;
}

const kindText: Record<RequestKind, string> = {
  leaveRequest: "Leave request",
  attendanceCorrection: "Attendance correction",
  expenseRequest: "Expense request",
  loan: "Loan",
  resignation: "Resignation",
  employeeDocument: "Document",
};

export function requestKindText(kind: RequestKind): string {
  return kindText[kind];
}

/** The canonical page of a request (WEB-36); a resignation is followed on My resignation. */
export function requestHref(kind: RequestKind, id: string): Route {
  switch (kind) {
    case "leaveRequest":
      return routes.leaveRequest(id);
    case "attendanceCorrection":
      return routes.attendanceCorrection(id);
    case "expenseRequest":
      return routes.expense(id);
    case "loan":
      return routes.loan(id);
    case "employeeDocument":
      return routes.document(id);
    case "resignation":
    default:
      return routes.exit;
  }
}

/** Each module's own list, where "My requests" counts link (DASH-22). */
export function requestListHref(kind: RequestKind): Route {
  switch (kind) {
    case "leaveRequest":
      return routes.leave;
    case "attendanceCorrection":
      return routes.attendance;
    case "expenseRequest":
      return routes.expenses;
    case "loan":
      return routes.loans;
    case "employeeDocument":
      return routes.documents;
    case "resignation":
    default:
      return routes.exit;
  }
}

/** "Birthday · Jan 3": the occasion's day and month only, never a year (DASH-26). */
export function celebrationText(kind: CelebrationKind, month: number, day: number): string {
  const occasion = kind === "birthday" ? "Birthday" : "Work anniversary";
  return `${occasion} · ${formatDayMonth(month, day)}`;
}

/** The next `count` holidays from `today` on (DASH-24). */
export function upcomingHolidays(
  holidays: GetMyShiftHolidayItem[],
  today: string,
  count = 3,
): GetMyShiftHolidayItem[] {
  return holidays
    .filter((holiday) => holiday.date >= today)
    .toSorted((a, b) => a.date.localeCompare(b.date))
    .slice(0, count);
}

type AwayPerson = { id: string; name: string; portion: string };
export type AwayDay = { date: string; people: AwayPerson[] };

function portionOf(entry: LeaveCalendarEntry): string {
  if (entry.halves.length !== 1) {
    return "Full day";
  }
  return entry.halves[0] === "morning" ? "Morning" : "Afternoon";
}

/**
 * Who is away (DASH-33): approved leave only, from `today` to today + 6, grouped by day in date
 * order, each person once a day with the portion.
 */
export function awayDays(entries: LeaveCalendarEntry[], today: string, days = 7): AwayDay[] {
  const last = addDays(today, days - 1);
  const byDate = new Map<string, AwayPerson[]>();
  for (const entry of entries) {
    if (entry.status !== "approved" || entry.date < today || entry.date > last) {
      continue;
    }
    const people = byDate.get(entry.date) ?? [];
    people.push({ id: entry.employee.id, name: entry.employee.name, portion: portionOf(entry) });
    byDate.set(entry.date, people);
  }
  return [...byDate.entries()]
    .toSorted(([a], [b]) => a.localeCompare(b))
    .map(([date, people]) => ({ date, people }));
}

/** More dots than this stop reading as people; a larger head count is shared out over them. */
const mostDots = 100;

/**
 * The head count as dots, each the index of its bucket, in the buckets' order: one per person up
 * to 100 people, and a share of 100 beyond.
 */
export function headCountDots(counts: number[]): number[] {
  const total = counts.reduce((sum, count) => sum + count, 0);
  const length = Math.min(total, mostDots);
  return Array.from({ length }, (_, index) => {
    const at = ((index + 0.5) / length) * total;
    let end = 0;
    return counts.findIndex((count) => {
      end += count;
      return at < end;
    });
  });
}
