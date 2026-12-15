import type { DayOfWeek, RequestListItem } from "@/lib/api/generated/model";

// The year of leave as the year card draws it (10-interface.md UI-77): pure functions of calendar
// dates (`YYYY-MM-DD`), with no time zone.

/** A live request on one date; `starts` and `ends` round the two ends of its run. */
type YearLeave = { request: RequestListItem; starts: boolean; ends: boolean };

export type YearDay = {
  date: string;
  past: boolean;
  today: boolean;
  /** A day the person works; every day is one while their shift is unknown. */
  working: boolean;
  holiday: string | null;
  leave: YearLeave | null;
};

export type YearMonth = {
  name: string;
  /** Empty cells before the 1st, Monday first. */
  offset: number;
  days: YearDay[];
};

const weekdays: DayOfWeek[] = [
  "monday",
  "tuesday",
  "wednesday",
  "thursday",
  "friday",
  "saturday",
  "sunday",
];

/** 0 for Monday to 6 for Sunday. */
function weekdayIndex(date: Date): number {
  return (date.getUTCDay() + 6) % 7;
}

/** Only these hold days (LEAVE-70); a rejected or cancelled request is not leave. */
function isLive(request: RequestListItem): boolean {
  return request.status === "approved" || request.status === "waiting";
}

/** The live requests that touch the year, earliest first. */
export function requestsOfYear(requests: RequestListItem[], year: number): RequestListItem[] {
  return requests
    .filter(
      (request) =>
        isLive(request) &&
        request.startDate <= `${String(year)}-12-31` &&
        request.endDate >= `${String(year)}-01-01`,
    )
    .toSorted((a, b) => a.startDate.localeCompare(b.startDate));
}

/** The twelve months of a year with the person's leave and holidays on their days. */
export function yearMonths({
  year,
  today,
  requests,
  holidays,
  workingDays,
}: {
  year: number;
  today: string;
  requests: RequestListItem[];
  holidays: { date: string; name: string }[];
  workingDays: DayOfWeek[] | undefined;
}): YearMonth[] {
  const live = requestsOfYear(requests, year);
  const holidayNames = new Map(holidays.map((holiday) => [holiday.date, holiday.name]));
  return Array.from({ length: 12 }, (_, month) => {
    const first = new Date(Date.UTC(year, month, 1));
    const length = new Date(Date.UTC(year, month + 1, 0)).getUTCDate();
    return {
      name: first.toLocaleDateString("en-US", { month: "short", timeZone: "UTC" }),
      offset: weekdayIndex(first),
      days: Array.from({ length }, (__, index) => {
        const day = new Date(Date.UTC(year, month, index + 1));
        const date = day.toISOString().slice(0, 10);
        const weekday = weekdays[weekdayIndex(day)];
        const request = live.find((item) => item.startDate <= date && item.endDate >= date);
        return {
          date,
          past: date < today,
          today: date === today,
          working:
            workingDays === undefined || (weekday !== undefined && workingDays.includes(weekday)),
          holiday: holidayNames.get(date) ?? null,
          leave:
            request === undefined
              ? null
              : { request, starts: request.startDate === date, ends: request.endDate === date },
        };
      }),
    };
  });
}
