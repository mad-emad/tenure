import { type RosterPerson, roster } from "../roster";

// Landing design 2, "Year": a made-up year of the demo's made-up company, one row a person and
// one cell a day. The days are invented here from each person's roster number, so the picture is
// the same on every visit; nothing is read from a real workspace.

export type DayKind = "none" | "weekend" | "work" | "ahead" | "annual" | "sick" | "holiday";

type YearRow = { person: RosterPerson; days: DayKind[]; joinedAt: number | null };

export type YearModel = {
  /** The first day of the picture, at midnight UTC. */
  start: Date;
  length: number;
  today: number;
  rows: YearRow[];
  /** Where each department's rows begin, in row order. */
  groups: { department: string; from: number; count: number }[];
  /** The first day of each month inside the picture. */
  months: { at: number; label: string }[];
};

export const yearSpan = { before: 300, after: 71 };

const dayMs = 86_400_000;
const departments = [
  "Leadership",
  "Engineering",
  "Product & Design",
  "Sales",
  "Customer Support",
  "People & Operations",
  "Finance",
];
// Month and day of the made-up company's public holidays.
const holidays = new Set(["1-1", "3-9", "5-1", "6-16", "8-24", "10-5", "11-18", "12-25"]);
const leaveLengths = [1, 1, 2, 3, 5, 5, 8, 10];
const weekdayNames = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
const monthNames = [
  "Jan",
  "Feb",
  "Mar",
  "Apr",
  "May",
  "Jun",
  "Jul",
  "Aug",
  "Sep",
  "Oct",
  "Nov",
  "Dec",
];

/** A small seeded generator (mulberry32): the same numbers for the same seed. */
function seeded(seed: number): () => number {
  let state = seed;
  return () => {
    state = (state + 0x6d2b79f5) | 0;
    let mixed = Math.imul(state ^ (state >>> 15), 1 | state);
    mixed = (mixed + Math.imul(mixed ^ (mixed >>> 7), 61 | mixed)) ^ mixed;
    return ((mixed ^ (mixed >>> 14)) >>> 0) / 4_294_967_296;
  };
}

function calendarOf(start: Date, length: number): DayKind[] {
  return Array.from({ length }, (_, index) => {
    const date = new Date(start.getTime() + index * dayMs);
    const weekday = date.getUTCDay();
    if (weekday === 0 || weekday === 6) {
      return "weekend";
    }
    const key = `${String(date.getUTCMonth() + 1)}-${String(date.getUTCDate())}`;
    return holidays.has(key) ? "holiday" : "work";
  });
}

/** Lays `kind` over working days from `from`, for `count` working days. */
function mark(days: DayKind[], from: number, count: number, kind: DayKind): void {
  let left = count;
  for (let index = from; index < days.length && left > 0; index += 1) {
    if (days[index] === "work") {
      days[index] = kind;
      left -= 1;
    }
  }
}

function rowOf(person: RosterPerson, calendar: DayKind[], today: number): YearRow {
  const random = seeded(person.number * 7919);
  const days = [...calendar];
  const blocks = 3 + Math.floor(random() * 3);
  for (let block = 0; block < blocks; block += 1) {
    const length = leaveLengths[Math.floor(random() * leaveLengths.length)] ?? 1;
    mark(days, Math.floor(random() * days.length), length, "annual");
  }
  const sickDays = 1 + Math.floor(random() * 4);
  for (let sick = 0; sick < sickDays; sick += 1) {
    mark(days, Math.floor(random() * today), 1 + Math.floor(random() * 1.4), "sick");
  }
  const joined = today - person.joinedDaysAgo;
  const joinedAt = joined > 0 ? joined : null;
  return {
    person,
    joinedAt,
    days: days.map((kind, index) => {
      if (joinedAt !== null && index < joinedAt) {
        return "none";
      }
      if (index > today && kind === "sick") {
        return "ahead";
      }
      return index > today && kind === "work" ? "ahead" : kind;
    }),
  };
}

function monthsOf(start: Date, length: number): YearModel["months"] {
  const months: YearModel["months"] = [];
  for (let index = 0; index < length; index += 1) {
    const date = new Date(start.getTime() + index * dayMs);
    if (date.getUTCDate() === 1) {
      months.push({ at: index, label: monthNames[date.getUTCMonth()] ?? "" });
    }
  }
  return months;
}

/** The picture around `now`: `yearSpan.before` days back and `yearSpan.after` days ahead. */
export function buildYear(now: Date): YearModel {
  const midnight = Date.UTC(now.getFullYear(), now.getMonth(), now.getDate());
  const start = new Date(midnight - yearSpan.before * dayMs);
  const length = yearSpan.before + yearSpan.after + 1;
  const today = yearSpan.before;
  const calendar = calendarOf(start, length);
  const ordered = departments.flatMap((department) =>
    roster.filter((person) => person.department === department),
  );
  const groups: YearModel["groups"] = [];
  for (const [index, person] of ordered.entries()) {
    const group = groups.at(-1);
    if (group?.department === person.department) {
      group.count += 1;
    } else {
      groups.push({ department: person.department, from: index, count: 1 });
    }
  }
  return {
    start,
    length,
    today,
    rows: ordered.map((person) => rowOf(person, calendar, today)),
    groups,
    months: monthsOf(start, length),
  };
}

const kindLabels: Record<DayKind, string> = {
  none: "Not joined yet",
  weekend: "Weekend",
  work: "Worked",
  ahead: "Working day ahead",
  annual: "Annual leave",
  sick: "Sick leave",
  holiday: "Public holiday",
};

/** What a cell says when it is pointed at: the day and what it was. */
export function describeDay(model: YearModel, row: number, day: number): string | null {
  const kind = model.rows[row]?.days[day];
  if (kind === undefined) {
    return null;
  }
  const date = new Date(model.start.getTime() + day * dayMs);
  const weekday = weekdayNames[date.getUTCDay()] ?? "";
  const month = monthNames[date.getUTCMonth()] ?? "";
  const when = `${weekday} ${String(date.getUTCDate())} ${month}`;
  const joined = model.rows[row]?.joinedAt === day ? "First day" : kindLabels[kind];
  return `${when}, ${joined.toLowerCase()}`;
}
