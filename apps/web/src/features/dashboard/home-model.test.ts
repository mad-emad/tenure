import { describe, expect, it } from "vitest";
import type { TodayResponse } from "@/lib/api/generated/model";
import {
  celebrationDate,
  clockMinutes,
  dayOfWeek,
  dayProgress,
  daySpan,
  dayStateText,
  daysBetween,
  homeDesignOf,
  nextHoliday,
  occasions,
  shortList,
  weekDates,
  whenText,
  workedMinutesAt,
  workedSpans,
} from "./home-model";

const punch = (kind: "checkIn" | "checkOut", occurredAt: string) => ({
  id: occurredAt,
  kind,
  occurredAt,
  localDate: occurredAt.slice(0, 10),
  localTime: occurredAt.slice(11, 19),
  source: "self" as const,
});

const today = (over: Partial<TodayResponse>): TodayResponse => ({
  workDate: "2026-12-18",
  state: "notCheckedIn",
  nextAction: "checkIn",
  workedMinutes: 0,
  holiday: null,
  punches: [],
  ...over,
});

describe("homeDesignOf", () => {
  it("reads a design from the address and ignores anything else", () => {
    expect(homeDesignOf("3")).toBe("3");
    expect(homeDesignOf("current")).toBe("current");
    expect(homeDesignOf("9")).toBeNull();
    expect(homeDesignOf(null)).toBeNull();
  });
});

describe("workedMinutesAt", () => {
  it("adds the open session up to now to the closed ones", () => {
    const day = today({
      state: "checkedIn",
      workedMinutes: 120,
      punches: [
        punch("checkIn", "2026-12-18T09:00:00Z"),
        punch("checkOut", "2026-12-18T11:00:00Z"),
        punch("checkIn", "2026-12-18T12:00:00Z"),
      ],
    });
    expect(workedMinutesAt(day, new Date("2026-12-18T12:45:30Z"))).toBe(165);
  });

  it("never shows less than the recorded figure", () => {
    const day = today({ state: "checkedOut", workedMinutes: 480 });
    expect(workedMinutesAt(day, new Date("2026-12-18T20:00:00Z"))).toBe(480);
  });
});

describe("the day on a clock", () => {
  it("reads the organization's clock and places it in the shift", () => {
    const span = daySpan({ startTime: "09:00:00", endTime: "17:00:00" });
    const minutes = clockMinutes(new Date("2026-12-18T11:00:00Z"), "Africa/Cairo");
    expect(minutes).toBe(13 * 60);
    expect(dayProgress(minutes, span)).toBe(0.5);
    expect(dayProgress(6 * 60, span)).toBe(0);
    expect(dayProgress(23 * 60, span)).toBe(1);
  });

  it("stands 9 to 5 in when no shift is in force and follows a night shift past midnight", () => {
    expect(daySpan(null)).toEqual({ start: 540, end: 1020 });
    expect(daySpan({ startTime: "22:00:00", endTime: "06:00:00" })).toEqual({
      start: 1320,
      end: 1800,
    });
  });
});

describe("dates around today", () => {
  it("counts days and says them in words", () => {
    expect(daysBetween("2026-12-18", "2027-01-01")).toBe(14);
    expect(whenText(0)).toBe("today");
    expect(whenText(1)).toBe("tomorrow");
    expect(whenText(14)).toBe("in 14 days");
    expect(whenText(-3)).toBe("3 days ago");
  });

  it("lists the week from Monday", () => {
    expect(weekDates("2026-12-18")).toEqual([
      "2026-12-14",
      "2026-12-15",
      "2026-12-16",
      "2026-12-17",
      "2026-12-18",
      "2026-12-19",
      "2026-12-20",
    ]);
    expect(dayOfWeek("2026-12-18")).toBe("friday");
  });

  it("places a celebration in the year nearest to today (DASH-14)", () => {
    expect(celebrationDate("2026-12-29", { month: 1, day: 3 })).toBe("2027-01-03");
    expect(celebrationDate("2027-01-02", { month: 12, day: 28 })).toBe("2026-12-28");
    expect(celebrationDate("2026-12-18", { month: 12, day: 20 })).toBe("2026-12-20");
  });

  it("finds the next holiday from today on", () => {
    const holidays = [
      { date: "2026-12-01", name: "Past", multiplier: 1 },
      { date: "2027-01-01", name: "New Year's Day", multiplier: 1 },
      { date: "2026-12-25", name: "Winter break", multiplier: 1 },
    ];
    expect(nextHoliday(holidays, "2026-12-18")).toMatchObject({ name: "Winter break", days: 7 });
    expect(nextHoliday([], "2026-12-18")).toBeNull();
  });
});

describe("dayStateText", () => {
  it("names a holiday and says the other states in words", () => {
    expect(dayStateText(today({ state: "checkedIn" }))).toBe("Checked in");
    expect(
      dayStateText(today({ state: "holiday", holiday: { name: "Founders' Day", multiplier: 1 } })),
    ).toBe("Founders' Day");
  });
});

describe("workedSpans", () => {
  it("places sessions on the day's clock and ends an open one at now", () => {
    const day = today({
      state: "checkedIn",
      punches: [
        punch("checkIn", "2026-12-18T09:00:00Z"),
        punch("checkOut", "2026-12-18T11:30:00Z"),
        punch("checkIn", "2026-12-18T12:15:00Z"),
      ],
    });
    expect(workedSpans(day, 13 * 60)).toEqual([
      { start: 540, end: 690 },
      { start: 735, end: 780 },
    ]);
  });
});

describe("occasions", () => {
  it("lists the next holidays and the week's celebrations in date order", () => {
    const list = occasions(
      "2026-12-18",
      [
        { date: "2027-01-01", name: "New Year's Day", multiplier: 1 },
        { date: "2026-12-25", name: "Winter break", multiplier: 1 },
      ],
      [
        {
          employeeId: "e1",
          name: "Lina Haddad",
          pictureUrl: null,
          kind: "birthday",
          month: 12,
          day: 20,
        },
        {
          employeeId: "e2",
          name: "Mateo Fernández",
          pictureUrl: null,
          kind: "workAnniversary",
          month: 12,
          day: 16,
        },
      ],
    );
    expect(list.map((entry) => [entry.title, entry.days])).toEqual([
      ["Mateo Fernández", -2],
      ["Lina Haddad", 2],
      ["Winter break", 7],
      ["New Year's Day", 14],
    ]);
  });
});

const person = (day: number) => ({
  employeeId: `e${String(day)}`,
  name: `Person ${String(day)}`,
  pictureUrl: null,
  kind: "birthday" as const,
  month: 12,
  day,
});

describe("shortList", () => {
  it("keeps every holiday and fills the rest with the nearest celebrations (DASH-24)", () => {
    const list = occasions(
      "2026-12-18",
      [
        { date: "2026-12-22", name: "Community Day", multiplier: 1 },
        { date: "2027-01-01", name: "New Year's Day", multiplier: 1 },
      ],
      [person(18), person(19), person(20), person(21), person(23)],
    );
    expect(shortList(list, 4).map((entry) => entry.title)).toEqual([
      "Person 18",
      "Person 19",
      "Community Day",
      "New Year's Day",
    ]);
  });

  it("leaves a short list as it is", () => {
    const list = occasions("2026-12-18", [], [person(19)]);
    expect(shortList(list, 6)).toEqual(list);
  });
});
