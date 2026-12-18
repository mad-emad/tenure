import type {
  CurrentShiftResponse,
  DayOfWeek,
  GetMyHomeCelebration,
  GetMyShiftHolidayItem,
  LeavePolicyBalance,
  TodayResponse,
} from "@/lib/api/generated/model";
import { addDays } from "./dashboard-display";

// What the home designs compute from the home's reads, as pure functions with unit tests. The
// rules of what the home shows stay those of DASH-20 to DASH-26; these only place the same
// facts on a clock, a week or a sentence.

/** The home designs Emad compares; `current` is the page as it was. */
export const homeDesigns = [
  { id: "current", name: "Current", idea: "The page as it is today" },
  { id: "1", name: "Daybreak", idea: "The working day as one arc" },
  { id: "2", name: "Mosaic", idea: "Tiles of figures at a glance" },
  { id: "3", name: "Brief", idea: "The day written as a short note" },
  { id: "4", name: "Week", idea: "Everything placed in time" },
  { id: "5", name: "Company", idea: "People and news first" },
] as const;

export type HomeDesignId = (typeof homeDesigns)[number]["id"];

export function homeDesignOf(value: string | null | undefined): HomeDesignId | null {
  return homeDesigns.find((design) => design.id === value)?.id ?? null;
}

const stateText: Record<TodayResponse["state"], string> = {
  notCheckedIn: "Not checked in",
  checkedIn: "Checked in",
  checkedOut: "Checked out",
  onLeave: "On leave",
  holiday: "Holiday",
  weekend: "Day off",
  notScheduled: "No shift today",
};

/** Today's state in two or three words; a holiday goes by its name. */
export function dayStateText(today: TodayResponse): string {
  return today.state === "holiday" && today.holiday !== null
    ? today.holiday.name
    : stateText[today.state];
}

/**
 * Minutes worked up to `now`: the closed sessions and, while checked in, the open one up to this
 * minute. Never less than the API's own figure, which is the record.
 */
export function workedMinutesAt(today: TodayResponse, now: Date): number {
  let total = 0;
  let open: number | null = null;
  for (const punch of today.punches) {
    const at = Date.parse(punch.occurredAt);
    if (punch.kind === "checkIn") {
      open ??= at;
    } else if (open !== null) {
      total += at - open;
      open = null;
    }
  }
  if (open !== null && today.state === "checkedIn") {
    total += Math.max(0, now.getTime() - open);
  }
  return Math.max(today.workedMinutes, Math.floor(total / 60_000));
}

/** "09:00:00" as minutes from midnight. */
function timeMinutes(value: string): number {
  const [hours = "0", minutes = "0"] = value.split(":");
  return Number(hours) * 60 + Number(minutes);
}

/** Minutes from midnight on the organization's clock. */
export function clockMinutes(now: Date, timeZone: string): number {
  const parts = new Intl.DateTimeFormat("en-US", {
    hour: "numeric",
    minute: "numeric",
    hourCycle: "h23",
    timeZone,
  }).formatToParts(now);
  const read = (type: string) => Number(parts.find((part) => part.type === type)?.value ?? 0);
  return read("hour") * 60 + read("minute");
}

/** "9:05 AM" on the organization's clock. */
export function clockText(now: Date, timeZone: string): string {
  return new Intl.DateTimeFormat("en-US", { timeStyle: "short", timeZone }).format(now);
}

export type DaySpan = { start: number; end: number };

/** The shift's day in minutes from midnight; 9 to 5 stands in when no shift is in force. */
export function daySpan(
  shift: Pick<CurrentShiftResponse, "startTime" | "endTime"> | null,
): DaySpan {
  if (shift === null) {
    return { start: 9 * 60, end: 17 * 60 };
  }
  const start = timeMinutes(shift.startTime);
  const end = timeMinutes(shift.endTime);
  // A shift that ends after midnight runs into the next day.
  return { start, end: end > start ? end : end + 24 * 60 };
}

/** Where a minute of the day falls between the shift's start and end, from 0 to 1. */
export function dayProgress(minutes: number, span: DaySpan): number {
  return Math.min(1, Math.max(0, (minutes - span.start) / (span.end - span.start)));
}

/** Whole days from one wall date to another. */
export function daysBetween(from: string, to: string): number {
  return Math.round((Date.parse(`${to}T00:00:00Z`) - Date.parse(`${from}T00:00:00Z`)) / 86_400_000);
}

/** "today", "tomorrow", "in 12 days", "3 days ago". */
export function whenText(days: number): string {
  if (days === 0) {
    return "today";
  }
  if (days === 1) {
    return "tomorrow";
  }
  if (days === -1) {
    return "yesterday";
  }
  return days > 0 ? `in ${String(days)} days` : `${String(-days)} days ago`;
}

const weekDays: DayOfWeek[] = [
  "sunday",
  "monday",
  "tuesday",
  "wednesday",
  "thursday",
  "friday",
  "saturday",
];

/** The weekday of a wall date. */
export function dayOfWeek(date: string): DayOfWeek {
  return weekDays[new Date(`${date}T00:00:00Z`).getUTCDay()] ?? "monday";
}

/** The seven dates of the week `today` is in, from Monday. */
export function weekDates(today: string): string[] {
  const offset = (new Date(`${today}T00:00:00Z`).getUTCDay() + 6) % 7;
  const monday = addDays(today, -offset);
  return Array.from({ length: 7 }, (_, index) => addDays(monday, index));
}

/**
 * The date a celebration falls on around `today`: its month and day in the year that puts it
 * nearest, since the list covers a week either side (DASH-14) and so can cross a new year.
 */
export function celebrationDate(
  today: string,
  entry: Pick<GetMyHomeCelebration, "month" | "day">,
): string {
  const year = Number(today.slice(0, 4));
  const stamp = (value: number) =>
    `${String(value)}-${String(entry.month).padStart(2, "0")}-${String(entry.day).padStart(2, "0")}`;
  return (
    [year - 1, year, year + 1]
      .map(stamp)
      .toSorted((a, b) => Math.abs(daysBetween(today, a)) - Math.abs(daysBetween(today, b)))[0] ??
    stamp(year)
  );
}

/** The next holiday from `today` on, with how many days away it is. */
export function nextHoliday(
  holidays: GetMyShiftHolidayItem[],
  today: string,
): (GetMyShiftHolidayItem & { days: number }) | null {
  const next = holidays
    .filter((holiday) => holiday.date >= today)
    .toSorted((a, b) => a.date.localeCompare(b.date))[0];
  return next === undefined ? null : { ...next, days: daysBetween(today, next.date) };
}

export type BalanceRow = {
  id: string;
  name: string;
  color: LeavePolicyBalance["policy"]["color"];
  available: number;
  /** The share of the year's days still free to book, 0 to 1; null when the policy has no cap. */
  share: number | null;
};

/** Each policy that applies, with what can be booked now and its share of the year's days. */
export function balanceRows(policies: LeavePolicyBalance[]): BalanceRow[] {
  return policies.flatMap(({ policy, figures }) => {
    if (figures === null) {
      return [];
    }
    const whole = figures.carriedForward + figures.granted + figures.adjusted;
    return [
      {
        id: policy.id,
        name: policy.name,
        color: policy.color,
        available: figures.availableNow,
        share: whole > 0 ? Math.min(1, Math.max(0, figures.availableNow / whole)) : null,
      },
    ];
  });
}

export type WorkedSpan = { start: number; end: number };

/**
 * The day's sessions in minutes from the work date's midnight, by the punches' own local times;
 * a session still open ends at `nowMinutes`.
 */
export function workedSpans(today: TodayResponse, nowMinutes: number): WorkedSpan[] {
  const spans: WorkedSpan[] = [];
  let open: number | null = null;
  for (const punch of today.punches) {
    const at =
      timeMinutes(punch.localTime) + daysBetween(today.workDate, punch.localDate) * 24 * 60;
    if (punch.kind === "checkIn") {
      open ??= at;
    } else if (open !== null) {
      spans.push({ start: open, end: at });
      open = null;
    }
  }
  if (open !== null && today.state === "checkedIn") {
    spans.push({ start: open, end: Math.max(open, nowMinutes) });
  }
  return spans;
}

export type Occasion = {
  key: string;
  date: string;
  /** Days from today; negative for a celebration earlier this week. */
  days: number;
  kind: "holiday" | GetMyHomeCelebration["kind"];
  title: string;
  person: Pick<GetMyHomeCelebration, "employeeId" | "name" | "pictureUrl"> | null;
};

/**
 * Holidays (the next `holidayCount`, DASH-24) and celebrations (DASH-26) as one list in date
 * order, for the designs that place them in time.
 */
export function occasions(
  today: string,
  holidays: GetMyShiftHolidayItem[],
  celebrations: GetMyHomeCelebration[],
  holidayCount = 3,
): Occasion[] {
  const days = holidays
    .filter((holiday) => holiday.date >= today)
    .toSorted((a, b) => a.date.localeCompare(b.date))
    .slice(0, holidayCount)
    .map((holiday): Occasion => ({
      key: `holiday-${holiday.date}`,
      date: holiday.date,
      days: daysBetween(today, holiday.date),
      kind: "holiday",
      title: holiday.name,
      person: null,
    }));
  const people = celebrations.map((entry): Occasion => {
    const date = celebrationDate(today, entry);
    return {
      key: `${entry.employeeId}-${entry.kind}`,
      date,
      days: daysBetween(today, date),
      kind: entry.kind,
      title: entry.name,
      person: entry,
    };
  });
  return [...days, ...people].toSorted(
    (a, b) => a.date.localeCompare(b.date) || a.title.localeCompare(b.title),
  );
}

/**
 * The occasions to list where room is short: every holiday stays, since the home always shows
 * the next ones (DASH-24), and the nearest celebrations take what is left, in date order.
 */
export function shortList(items: Occasion[], limit: number): Occasion[] {
  const holidays = items.filter((entry) => entry.kind === "holiday");
  const people = items
    .filter((entry) => entry.kind !== "holiday")
    .slice(0, Math.max(0, limit - holidays.length));
  const keep = new Set([...holidays, ...people]);
  return items.filter((entry) => keep.has(entry));
}
