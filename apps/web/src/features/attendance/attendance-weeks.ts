import type { Status } from "@/components/shared/status-tones";
import type { CurrentShiftResponse, DayResponse } from "@/lib/api/generated/model";
import { dayBadge, dayReference, weekFromMonday } from "./attendance-display";

/** One row of the month calendar: Monday to Sunday, `null` where the day is in another month. */
export type CalendarWeek = {
  /** The ISO-8601 week number (weeks start on Monday; week 1 holds the year's first Thursday). */
  number: number;
  dates: (string | null)[];
  /** The minutes worked on this row's days of the month, as the API counted each day. */
  workedMinutes: number;
  /** Whether the API has reached any of the row's days; a row wholly in the future has no total. */
  reached: boolean;
};

const dayMs = 86_400_000;

function utc(date: string): number {
  return Date.UTC(
    Number(date.slice(0, 4)),
    Number(date.slice(5, 7)) - 1,
    Number(date.slice(8, 10)),
  );
}

function iso(time: number): string {
  return new Date(time).toISOString().slice(0, 10);
}

/** The ISO-8601 week number of a date (`YYYY-MM-DD`). */
export function isoWeek(date: string): number {
  const time = utc(date);
  const weekday = (new Date(time).getUTCDay() + 6) % 7;
  const thursday = time + (3 - weekday) * dayMs;
  const yearStart = Date.UTC(new Date(thursday).getUTCFullYear(), 0, 1);
  return Math.floor((thursday - yearStart) / dayMs / 7) + 1;
}

// The calendar of My attendance (UI-58) in weeks, Monday first as the shift form orders the week,
// each with its number and the hours worked in it. The month runs from `from` to `to`; `days` are
// the days the API has reached, with the minutes it counted (ATT-30), so a week's total is only a
// sum and never a second calculation.
export function monthWeeks(from: string, to: string, days: DayResponse[]): CalendarWeek[] {
  const worked = new Map(days.map((day) => [day.date, day.workedMinutes]));
  const first = utc(from);
  const last = utc(to);
  const lead = (new Date(first).getUTCDay() + 6) % 7;
  const weeks: CalendarWeek[] = [];
  for (let monday = first - lead * dayMs; monday <= last; monday += 7 * dayMs) {
    const dates = Array.from({ length: 7 }, (_, index) => {
      const time = monday + index * dayMs;
      return time < first || time > last ? null : iso(time);
    });
    const inMonth = dates.filter((date) => date !== null);
    weeks.push({
      number: isoWeek(iso(monday)),
      dates,
      workedMinutes: inMonth.reduce((sum, date) => sum + (worked.get(date) ?? 0), 0),
      reached: inMonth.some((date) => worked.has(date)),
    });
  }
  return weeks;
}

const tenths = new Intl.NumberFormat("en", { maximumFractionDigits: 1 });

/** "38 h", "7.5 h": hours to one decimal, for a calendar tile or a week's total where room is short. */
export function shortHours(minutes: number): string {
  return `${tenths.format(Math.round(minutes / 6) / 10)} h`;
}

/**
 * A week's total for the calendar's last column: its hours once the API has reached any of its
 * days ("0 h" when none was worked), and null for a week wholly in the future, which shows a dash.
 */
export function weekTotal(week: Pick<CalendarWeek, "reached" | "workedMinutes">): string | null {
  return week.reached ? shortHours(week.workedMinutes) : null;
}

/** "38.5" from the calendar's "38.5 h", for a week's "38.5 of 40 h". */
export function hoursFigure(minutes: number): string {
  return shortHours(minutes).replace(/ h$/, "");
}

/**
 * The shift's hours a week's worked time is read against: the sum of the reference of each day
 * the API has reached in the row (`dayReference`: a full day, a half day on a half-day leave,
 * nothing on a weekend, a holiday or full-day leave). Null when no day of the row has one. Like
 * the day's own reference it is only a measure to read the hours by; it decides nothing.
 */
export function weekReference(
  week: Pick<CalendarWeek, "dates">,
  byDate: ReadonlyMap<string, DayResponse>,
  shift: Pick<CurrentShiftResponse, "name" | "since" | "fullDayMinutes" | "halfDayMinutes"> | null,
): number | null {
  let minutes = 0;
  for (const date of week.dates) {
    const day = date === null ? undefined : byDate.get(date);
    if (day !== undefined) {
      minutes += dayReference(day, shift)?.minutes ?? 0;
    }
  }
  return minutes === 0 ? null : minutes;
}

/** One arc of a week's ring: a working day, as long as the shift's hours for it. */
export type RingSegment = {
  date: string;
  minutes: number;
  /** The day's status as the API gave it, or null for a working day still to come. */
  status: Status | null;
};

/**
 * The arcs of a week's ring on the month card (UI-58): each working day of the row in order, as
 * long as the shift's day it is read against (`dayReference`: a full day, a half day on a
 * half-day leave), in its status. Days the shift does not cover (weekends, holidays, full-day
 * leave) have no arc. A day after the last one the API reached is an arc still to come when the
 * shift in force works on its weekday, so the running week shows how far it has got. Like the week's
 * reference it only draws what the API and the shift say; it decides nothing.
 */
export function weekRing(
  week: Pick<CalendarWeek, "dates">,
  byDate: ReadonlyMap<string, DayResponse>,
  shift: Pick<
    CurrentShiftResponse,
    "name" | "since" | "fullDayMinutes" | "halfDayMinutes" | "workingDays"
  > | null,
): RingSegment[] {
  const segments: RingSegment[] = [];
  // Only a day after the last one the API reached is still to come; an earlier gap is not.
  const reached = week.dates.findLast((date) => date !== null && byDate.has(date)) ?? null;
  week.dates.forEach((date, column) => {
    if (date === null || shift === null) {
      return;
    }
    const day = byDate.get(date);
    if (day !== undefined) {
      const reference = dayReference(day, shift);
      if (reference !== null) {
        segments.push({ date, minutes: reference.minutes, status: dayBadge(day) });
      }
      return;
    }
    const weekday = weekFromMonday[column];
    const ahead = reached !== null && date > reached && date >= shift.since;
    if (ahead && weekday !== undefined && shift.workingDays.includes(weekday)) {
      segments.push({ date, minutes: shift.fullDayMinutes, status: null });
    }
  });
  return segments;
}
