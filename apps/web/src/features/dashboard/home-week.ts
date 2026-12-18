import type {
  CurrentShiftResponse,
  DayResponse,
  GetMyHomeCelebration,
  GetMyShiftHolidayItem,
  ListAnnouncementsItem,
} from "@/lib/api/generated/model";
import { celebrationDate, dayOfWeek, daysBetween, weekDates } from "./home-model";

// The "Week" home design's reading of the same facts: this week's seven days as one row, and
// what happened lately in time order. Pure, with unit tests.

export type WeekDayKind =
  | "worked"
  | "partial"
  | "missed"
  | "leave"
  | "holiday"
  | "off"
  | "open"
  | "ahead";

export type WeekDay = {
  date: string;
  /** "Mon" */
  weekday: string;
  dayNumber: number;
  when: "past" | "today" | "future";
  kind: WeekDayKind;
  minutes: number;
  /** The share of a full day worked, 0 to 1. */
  fill: number;
  /** The day in words, for people who do not see the bar. */
  label: string;
};

const kinds: Record<DayResponse["status"], { kind: WeekDayKind; label: string }> = {
  present: { kind: "worked", label: "Present" },
  halfDay: { kind: "partial", label: "Half day" },
  incomplete: { kind: "partial", label: "Incomplete" },
  absent: { kind: "missed", label: "Absent" },
  notCheckedIn: { kind: "open", label: "Not checked in" },
  leave: { kind: "leave", label: "On leave" },
  halfDayLeave: { kind: "leave", label: "Half-day leave" },
  holiday: { kind: "holiday", label: "Holiday" },
  weekend: { kind: "off", label: "Day off" },
};

function futureDay(
  date: string,
  shift: Pick<CurrentShiftResponse, "workingDays"> | null,
  holidays: GetMyShiftHolidayItem[],
): { kind: WeekDayKind; label: string } {
  const holiday = holidays.find((entry) => entry.date === date);
  if (holiday !== undefined) {
    return { kind: "holiday", label: holiday.name };
  }
  return shift !== null && shift.workingDays.includes(dayOfWeek(date))
    ? { kind: "ahead", label: "Working day" }
    : { kind: "off", label: "Day off" };
}

type WeekInput = {
  today: string;
  days: DayResponse[];
  shift: Pick<CurrentShiftResponse, "workingDays" | "fullDayMinutes"> | null;
  holidays: GetMyShiftHolidayItem[];
  /** Minutes worked today up to this minute. */
  liveMinutes: number;
};

function whenOf(date: string, today: string): WeekDay["when"] {
  if (date === today) {
    return "today";
  }
  return date < today ? "past" : "future";
}

function weekdayText(date: string): string {
  return new Intl.DateTimeFormat("en-US", { weekday: "short", timeZone: "UTC" }).format(
    new Date(`${date}T00:00:00Z`),
  );
}

function fillOf(minutes: number, shift: WeekInput["shift"]): number {
  return Math.min(1, Math.max(0, minutes / (shift?.fullDayMinutes ?? 480)));
}

function weekDay(date: string, input: WeekInput): WeekDay {
  const { shift } = input;
  const recorded = input.days.find((day) => day.date === date);
  const when = whenOf(date, input.today);
  const minutes = when === "today" ? input.liveMinutes : (recorded?.workedMinutes ?? 0);
  const { kind, label } =
    recorded === undefined || when === "future"
      ? futureDay(date, shift, input.holidays)
      : kinds[recorded.status];
  return {
    date,
    weekday: weekdayText(date),
    dayNumber: Number(date.slice(8, 10)),
    when,
    kind: kind === "open" && minutes > 0 ? "worked" : kind,
    minutes,
    fill: fillOf(minutes, shift),
    label: recorded?.holiday?.name ?? label,
  };
}

/**
 * The week `today` is in, Monday first: each past day as attendance recorded it, today with the
 * minutes worked up to now, and the days ahead by the shift's working days and the holidays.
 */
export function weekDays(input: WeekInput): WeekDay[] {
  return weekDates(input.today).map((date) => weekDay(date, input));
}

/** The minutes worked over the week's days so far, and on how many of them. */
export function weekTotal(week: WeekDay[]): { minutes: number; days: number } {
  const worked = week.filter((day) => day.when !== "future" && day.minutes > 0);
  return { minutes: worked.reduce((sum, day) => sum + day.minutes, 0), days: worked.length };
}

export type EarlierEntry = {
  key: string;
  /** When it happened, for the order: a timestamp, or a wall date's midnight. */
  at: string;
  title: string;
  note: string;
  /** Days from today for a celebration, which has a day and no time; null for a post. */
  days: number | null;
  announcementId: string | null;
  person: Pick<GetMyHomeCelebration, "employeeId" | "name" | "pictureUrl"> | null;
};

/**
 * What happened lately, newest first: the newest announcements (DASH-23) and the celebrations
 * of the past week (DASH-26).
 */
export function earlierEntries(
  today: string,
  announcements: Pick<ListAnnouncementsItem, "id" | "title" | "authorName" | "createdAt">[],
  celebrations: GetMyHomeCelebration[],
): EarlierEntry[] {
  const posts = announcements.map((item): EarlierEntry => ({
    key: item.id,
    at: item.createdAt,
    title: item.title,
    note: item.authorName,
    days: null,
    announcementId: item.id,
    person: null,
  }));
  const people = celebrations.flatMap((entry): EarlierEntry[] => {
    const date = celebrationDate(today, entry);
    const days = daysBetween(today, date);
    return days >= 0
      ? []
      : [
          {
            key: `${entry.employeeId}-${entry.kind}`,
            at: `${date}T00:00:00Z`,
            title: entry.name,
            note: entry.kind === "birthday" ? "Birthday" : "Work anniversary",
            days,
            announcementId: null,
            person: entry,
          },
        ];
  });
  return [...posts, ...people].toSorted((a, b) => b.at.localeCompare(a.at));
}
