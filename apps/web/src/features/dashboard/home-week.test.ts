import { describe, expect, it } from "vitest";
import type { DayResponse } from "@/lib/api/generated/model";
import { earlierEntries, weekDays, weekTotal } from "./home-week";

const day = (date: string, status: DayResponse["status"], workedMinutes = 0): DayResponse => ({
  date,
  status,
  workedMinutes,
  isCurrentWorkDate: false,
  leaveHalf: null,
  otherHalf: null,
  holiday: null,
  punches: [],
});

const shift = {
  workingDays: ["monday", "tuesday", "wednesday", "thursday", "friday"] as const,
  fullDayMinutes: 480,
};

describe("weekDays", () => {
  // 2026-12-16 is a Wednesday; its week runs Monday the 14th to Sunday the 20th.
  const week = weekDays({
    today: "2026-12-16",
    days: [
      day("2026-12-14", "present", 480),
      day("2026-12-15", "absent"),
      day("2026-12-16", "notCheckedIn"),
    ],
    shift: { ...shift, workingDays: [...shift.workingDays] },
    holidays: [{ date: "2026-12-18", name: "Founders' Day", multiplier: 2 }],
    liveMinutes: 120,
  });

  it("runs Monday to Sunday with today marked", () => {
    expect(week.map((entry) => entry.weekday)).toEqual([
      "Mon",
      "Tue",
      "Wed",
      "Thu",
      "Fri",
      "Sat",
      "Sun",
    ]);
    expect(week.map((entry) => entry.when)).toEqual([
      "past",
      "past",
      "today",
      "future",
      "future",
      "future",
      "future",
    ]);
  });

  it("takes past days from attendance and today from the minutes worked so far", () => {
    expect(week[0]).toMatchObject({ kind: "worked", fill: 1, label: "Present" });
    expect(week[1]).toMatchObject({ kind: "missed", minutes: 0 });
    expect(week[2]).toMatchObject({ kind: "worked", minutes: 120, fill: 0.25 });
  });

  it("reads the days ahead from the shift and the holidays", () => {
    expect(week[3]).toMatchObject({ kind: "ahead", label: "Working day" });
    expect(week[4]).toMatchObject({ kind: "holiday", label: "Founders' Day" });
    expect(week[5]).toMatchObject({ kind: "off", label: "Day off" });
  });

  it("totals the week's work so far", () => {
    expect(weekTotal(week)).toEqual({ minutes: 600, days: 2 });
  });

  it("shows every day ahead as off when no shift is in force", () => {
    const bare = weekDays({
      today: "2026-12-16",
      days: [],
      shift: null,
      holidays: [],
      liveMinutes: 0,
    });
    expect(bare[3]?.kind).toBe("off");
    expect(bare[2]?.kind).toBe("off");
  });
});

const post = (id: string, createdAt: string) => ({
  id,
  title: `Post ${id}`,
  authorName: "Amara Okafor",
  createdAt,
});

describe("earlierEntries", () => {
  it("lists posts and last week's celebrations newest first, without the days ahead", () => {
    const entries = earlierEntries(
      "2026-12-16",
      [post("a", "2026-12-15T09:00:00Z"), post("b", "2026-12-10T09:00:00Z")],
      [
        {
          employeeId: "e1",
          name: "Lina Haddad",
          pictureUrl: null,
          kind: "birthday",
          month: 12,
          day: 13,
        },
        {
          employeeId: "e2",
          name: "Mateo Fernández",
          pictureUrl: null,
          kind: "birthday",
          month: 12,
          day: 17,
        },
      ],
    );
    expect(entries.map((entry) => entry.key)).toEqual(["a", "e1-birthday", "b"]);
    expect(entries[1]).toMatchObject({ note: "Birthday", days: -3 });
  });
});
