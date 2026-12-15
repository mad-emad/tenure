import { describe, expect, it } from "vitest";
import type { DayOfWeek, DayResponse } from "@/lib/api/generated/model";
import {
  hoursFigure,
  isoWeek,
  monthWeeks,
  shortHours,
  weekReference,
  weekRing,
  weekTotal,
} from "./attendance-weeks";

const day = (date: string, workedMinutes: number): DayResponse => ({
  date,
  status: "present",
  workedMinutes,
  isCurrentWorkDate: false,
  leaveHalf: null,
  otherHalf: null,
  holiday: null,
  punches: [],
});

describe("isoWeek", () => {
  it("numbers weeks from the one holding the year's first Thursday", () => {
    expect(isoWeek("2027-01-04")).toBe(1);
    expect(isoWeek("2027-03-08")).toBe(10);
    expect(isoWeek("2026-12-31")).toBe(53);
  });

  it("puts the first days of January in the last week of the year before", () => {
    expect(isoWeek("2027-01-01")).toBe(53);
    expect(isoWeek("2027-01-03")).toBe(53);
  });
});

describe("monthWeeks", () => {
  it("lays the month out Monday first, blanking days of other months", () => {
    // March 2027 starts on a Monday and ends on a Wednesday.
    const weeks = monthWeeks("2027-03-01", "2027-03-31", []);
    expect(weeks).toHaveLength(5);
    expect(weeks[0]?.dates[0]).toBe("2027-03-01");
    expect(weeks[4]?.dates).toEqual([
      "2027-03-29",
      "2027-03-30",
      "2027-03-31",
      null,
      null,
      null,
      null,
    ]);
    expect(weeks.map((week) => week.number)).toEqual([9, 10, 11, 12, 13]);
  });

  it("leads with blanks when the month starts mid-week", () => {
    // April 2027 starts on a Thursday.
    const weeks = monthWeeks("2027-04-01", "2027-04-30", []);
    expect(weeks[0]?.dates).toEqual([
      null,
      null,
      null,
      "2027-04-01",
      "2027-04-02",
      "2027-04-03",
      "2027-04-04",
    ]);
    expect(weeks).toHaveLength(5);
  });

  it("sums the minutes the API counted for each week's days of the month", () => {
    const weeks = monthWeeks("2027-03-01", "2027-03-31", [
      day("2027-03-01", 480),
      day("2027-03-02", 450),
      day("2027-03-08", 240),
    ]);
    expect(weeks[0]?.workedMinutes).toBe(930);
    expect(weeks[1]?.workedMinutes).toBe(240);
    expect(weeks[2]?.workedMinutes).toBe(0);
  });

  it("marks a week reached only when the API returned one of its days", () => {
    const weeks = monthWeeks("2027-03-01", "2027-03-31", [day("2027-03-08", 0)]);
    expect(weeks.map((week) => week.reached)).toEqual([false, true, false, false, false]);
  });
});

describe("shortHours", () => {
  it("shows whole hours without a decimal and others to one decimal", () => {
    expect(shortHours(2280)).toBe("38 h");
    expect(shortHours(450)).toBe("7.5 h");
    expect(shortHours(442)).toBe("7.4 h");
    expect(shortHours(0)).toBe("0 h");
  });
});

describe("weekTotal", () => {
  it("shows the hours of a reached week, zero included", () => {
    expect(weekTotal({ reached: true, workedMinutes: 2280 })).toBe("38 h");
    expect(weekTotal({ reached: true, workedMinutes: 0 })).toBe("0 h");
  });

  it("has no total for a week wholly in the future", () => {
    expect(weekTotal({ reached: false, workedMinutes: 0 })).toBeNull();
  });
});

const shift = { name: "Day shift", since: "2026-01-01", fullDayMinutes: 480, halfDayMinutes: 240 };

function statusDay(date: string, status: DayResponse["status"], half = false): DayResponse {
  return {
    date,
    status,
    workedMinutes: 0,
    isCurrentWorkDate: false,
    leaveHalf: half ? "morning" : null,
    otherHalf: half ? "worked" : null,
    holiday: null,
    punches: [],
  };
}

const firstWeek = {
  dates: ["2026-11-30", "2026-12-01", "2026-12-02", "2026-12-03", "2026-12-04", "2026-12-05", null],
};

describe("weekReference", () => {
  it("sums a full day for each working day and a half day on a half-day leave", () => {
    const days = [
      statusDay("2026-12-01", "present"),
      statusDay("2026-12-02", "halfDayLeave", true),
      statusDay("2026-12-03", "absent"),
      statusDay("2026-12-04", "leave"),
      statusDay("2026-12-05", "weekend"),
    ];
    const byDate = new Map(days.map((d) => [d.date, d]));
    // 30 November belongs to another month's data and the last cell is outside the month.
    expect(weekReference(firstWeek, byDate, shift)).toBe(480 + 240 + 480);
  });

  it("is null when no reached day has a reference, or there is no shift", () => {
    const weekend = new Map([["2026-12-05", statusDay("2026-12-05", "weekend")]]);
    expect(weekReference(firstWeek, weekend, shift)).toBeNull();
    const worked = new Map([["2026-12-01", statusDay("2026-12-01", "present")]]);
    expect(weekReference(firstWeek, worked, null)).toBeNull();
  });
});

describe("hoursFigure", () => {
  it("drops the unit from the calendar's short hours", () => {
    expect(hoursFigure(2310)).toBe("38.5");
    expect(hoursFigure(2400)).toBe("40");
  });
});

describe("weekRing", () => {
  const workingDays: DayOfWeek[] = ["monday", "tuesday", "wednesday", "thursday", "friday"];
  const ringShift = { ...shift, workingDays };

  it("gives each working day an arc in its status, as long as its shift day", () => {
    const days = [
      statusDay("2026-12-01", "present"),
      statusDay("2026-12-02", "halfDayLeave", true),
      statusDay("2026-12-03", "absent"),
      statusDay("2026-12-04", "leave"),
      statusDay("2026-12-05", "weekend"),
    ];
    const byDate = new Map(days.map((d) => [d.date, d]));
    expect(weekRing(firstWeek, byDate, ringShift)).toEqual([
      { date: "2026-12-01", minutes: 480, status: "present" },
      { date: "2026-12-02", minutes: 240, status: "halfDayLeave" },
      { date: "2026-12-03", minutes: 480, status: "absent" },
    ]);
  });

  it("adds the working days still to come in the running week, and none without a shift", () => {
    const today = { ...statusDay("2026-12-01", "incomplete"), isCurrentWorkDate: true };
    const byDate = new Map([[today.date, today]]);
    expect(weekRing(firstWeek, byDate, ringShift)).toEqual([
      { date: "2026-12-01", minutes: 480, status: "checkedIn" },
      { date: "2026-12-02", minutes: 480, status: null },
      { date: "2026-12-03", minutes: 480, status: null },
      { date: "2026-12-04", minutes: 480, status: null },
    ]);
    expect(weekRing(firstWeek, byDate, null)).toEqual([]);
  });
});
