import type { LeaveCalendarCalendarResponse } from "@/lib/api/generated/model";
import { addDays } from "./dashboard-display";

// The month grid of the team calendar (DASH-34): one row per direct report, one column per day.

const monthPattern = /^\d{4}-(0[1-9]|1[0-2])$/;

/** The month in `?month=2027-03`, or today's month; its first and last date. */
export function monthRange(
  month: string | null,
  today: string,
): { month: string; from: string; to: string } {
  const chosen = month !== null && monthPattern.test(month) ? month : today.slice(0, 7);
  const from = `${chosen}-01`;
  const to = addDays(`${shiftMonth(chosen, 1)}-01`, -1);
  return { month: chosen, from, to };
}

/** "2027-03" moved by whole months. */
export function shiftMonth(month: string, delta: number): string {
  const [year = 0, number = 1] = month.split("-").map(Number);
  const index = year * 12 + (number - 1) + delta;
  const shifted = String((index % 12) + 1).padStart(2, "0");
  return `${String(Math.floor(index / 12))}-${shifted}`;
}

/** Every date from `from` to `to`. */
export function datesBetween(from: string, to: string): string[] {
  const dates: string[] = [];
  for (let date = from; date <= to; date = addDays(date, 1)) {
    dates.push(date);
  }
  return dates;
}

/** Approved leave, waiting leave ("requested") or a holiday of the person's shift. */
export type CalendarCell =
  | { kind: "leave"; portion: "full" | "morning" | "afternoon" }
  | { kind: "requested" }
  | { kind: "holiday"; name: string };

/** A cell's colour: a half day has one of its own; every other cell takes its state's. */
export type Tone = CalendarCell["kind"] | "half";

export function toneOf(cell: CalendarCell): Tone {
  return cell.kind === "leave" && cell.portion !== "full" ? "half" : cell.kind;
}

/** What joins two neighbouring days into one mark: the same state, both whole days. */
function runKey(cell: CalendarCell | undefined): string | null {
  if (cell === undefined || toneOf(cell) === "half") {
    return null;
  }
  return cell.kind === "holiday" ? `holiday/${cell.name}` : cell.kind;
}

/** Whether a day opens and closes its run of joined days: both for a day that stands alone. */
export function runEnds(
  cell: CalendarCell,
  before: CalendarCell | undefined,
  after: CalendarCell | undefined,
): { starts: boolean; ends: boolean } {
  const key = runKey(cell);
  return {
    starts: key === null || runKey(before) !== key,
    ends: key === null || runKey(after) !== key,
  };
}

export type CalendarRow = {
  id: string;
  name: string;
  pictureUrl: string | null;
  cells: Map<string, CalendarCell>;
};

function portionOf(halves: string[]): "full" | "morning" | "afternoon" {
  if (halves.length !== 1) {
    return "full";
  }
  return halves[0] === "morning" ? "morning" : "afternoon";
}

function leaveCells(data: LeaveCalendarCalendarResponse): Map<string, Map<string, CalendarCell>> {
  const byPerson = new Map<string, Map<string, CalendarCell>>();
  const halves = new Map<string, Set<string>>();
  for (const entry of data.leave) {
    const cells = byPerson.get(entry.employee.id) ?? new Map<string, CalendarCell>();
    byPerson.set(entry.employee.id, cells);
    if (entry.status === "approved") {
      const key = `${entry.employee.id}/${entry.date}`;
      const taken = halves.get(key) ?? new Set<string>();
      entry.halves.forEach((half) => taken.add(half));
      halves.set(key, taken);
      cells.set(entry.date, { kind: "leave", portion: portionOf([...taken]) });
    } else if (entry.status === "waiting" && !cells.has(entry.date)) {
      cells.set(entry.date, { kind: "requested" });
    }
  }
  for (const holiday of data.holidays) {
    const cells = byPerson.get(holiday.employee.id) ?? new Map<string, CalendarCell>();
    byPerson.set(holiday.employee.id, cells);
    cells.set(holiday.date, { kind: "holiday", name: holiday.name });
  }
  return byPerson;
}

/**
 * One row per current direct report, plus anyone the calendar names who has since left the
 * team, sorted by name. Approved leave wins over a waiting request on the same day, and a
 * holiday over both.
 */
export function calendarRows(
  members: { id: string; name: string; pictureUrl?: string | null }[],
  data: LeaveCalendarCalendarResponse,
): CalendarRow[] {
  const cells = leaveCells(data);
  const people = new Map(
    members.map((member) => [
      member.id,
      { name: member.name, pictureUrl: member.pictureUrl ?? null },
    ]),
  );
  for (const entry of [...data.leave, ...data.holidays]) {
    if (!people.has(entry.employee.id)) {
      people.set(entry.employee.id, { name: entry.employee.name, pictureUrl: null });
    }
  }
  return [...people.entries()]
    .map(([id, person]) => ({
      id,
      ...person,
      cells: cells.get(id) ?? new Map<string, CalendarCell>(),
    }))
    .toSorted((a, b) => a.name.localeCompare(b.name));
}
