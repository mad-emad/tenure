import { describe, expect, it } from "vitest";
import type { TodayResponse } from "@/lib/api/generated/model";
import {
  dayBadge,
  halfDayText,
  monthLabel,
  monthParamRange,
  monthRange,
  percentageText,
  punchIntervals,
  shiftMonth,
  timelineOffset,
  todayText,
  workingDaysText,
  zoneToday,
} from "./attendance-display";

const today = (
  state: TodayResponse["state"],
  extra: Partial<TodayResponse> = {},
): TodayResponse => ({
  workDate: "2027-03-08",
  state,
  nextAction: "none",
  workedMinutes: 0,
  holiday: null,
  punches: [],
  ...extra,
});

describe("monthRange and shiftMonth", () => {
  it("covers a whole month, including February in a leap year", () => {
    expect(monthRange("2027-03-10")).toEqual({ from: "2027-03-01", to: "2027-03-31" });
    expect(monthRange("2028-02-14")).toEqual({ from: "2028-02-01", to: "2028-02-29" });
  });

  it("moves across a year", () => {
    expect(shiftMonth("2027-01-31", -1)).toBe("2026-12-01");
    expect(shiftMonth("2026-12-07", 1)).toBe("2027-01-01");
    expect(monthLabel("2026-11-30")).toBe("November 2026");
  });
});

const time = () => "9:02 AM";

describe("todayText (ATT-62)", () => {
  const punch = {
    id: "p",
    kind: "checkIn" as const,
    occurredAt: "2027-03-08T14:02:00Z",
    localDate: "2027-03-08",
    localTime: "09:02:00",
    source: "self" as const,
  };

  it("names each state", () => {
    expect(todayText(today("checkedIn", { punches: [punch] }), time)).toBe("Checked in at 9:02 AM");
    expect(todayText(today("checkedOut", { workedMinutes: 470 }), time)).toBe(
      "Checked out, 7 h 50 min",
    );
    expect(todayText(today("onLeave"), time)).toBe("On leave");
    expect(todayText(today("notCheckedIn"), time)).toBe("Not checked in");
    expect(
      todayText(today("holiday", { holiday: { name: "Community Day", multiplier: 1 } }), time),
    ).toBe("Holiday: Community Day");
  });
});

describe("workingDaysText", () => {
  it("shortens a run and lists the rest", () => {
    expect(workingDaysText(["friday", "monday", "tuesday", "wednesday", "thursday"])).toBe(
      "Mon–Fri",
    );
    expect(workingDaysText(["sunday", "tuesday", "thursday"])).toBe("Tue, Thu, Sun");
  });
});

describe("percentageText (ATT-31)", () => {
  it("shows one decimal, or a dash when nothing was expected", () => {
    expect(percentageText(91.4)).toBe("91.4 %");
    expect(percentageText(50)).toBe("50.0 %");
    expect(percentageText(null)).toBe("–");
  });
});

describe("zoneToday and monthParamRange", () => {
  it("reads today in the organization's zone, not the browser's", () => {
    const instant = new Date("2027-03-10T03:00:00Z");
    expect(zoneToday("America/New_York", instant)).toBe("2027-03-09");
    expect(zoneToday("Asia/Tokyo", instant)).toBe("2027-03-10");
  });

  it("uses the month parameter, or today's month when it is missing or malformed", () => {
    expect(monthParamRange("2027-02", "2027-03-10")).toEqual({
      from: "2027-02-01",
      to: "2027-02-28",
    });
    expect(monthParamRange(null, "2027-03-10").from).toBe("2027-03-01");
    expect(monthParamRange("2027-13", "2027-03-10").from).toBe("2027-03-01");
  });
});

describe("timelineOffset", () => {
  it("places a punch on the work date's line, an overnight one past midnight capped at the end", () => {
    expect(timelineOffset("2027-03-08", "2027-03-08", "12:00:00")).toBe(50);
    expect(timelineOffset("2027-03-08", "2027-03-09", "06:00:00")).toBe(100);
  });
});

const at = (id: string, kind: "checkIn" | "checkOut") => ({
  id,
  kind,
  occurredAt: "2027-03-08T14:00:00Z",
  localDate: "2027-03-08",
  localTime: "09:00:00",
  source: "self" as const,
});

describe("punchIntervals", () => {
  it("pairs each check-in with the next check-out and leaves the last one open", () => {
    const pairs = punchIntervals([at("a", "checkIn"), at("b", "checkOut"), at("c", "checkIn")]);
    expect(pairs.map((p) => [p.start.id, p.end?.id ?? null])).toEqual([
      ["a", "b"],
      ["c", null],
    ]);
  });
});

describe("dayBadge (ATT-22)", () => {
  it("reads an open check-in on the current work date as Checked in", () => {
    expect(dayBadge({ status: "incomplete", isCurrentWorkDate: true })).toBe("checkedIn");
  });

  it("keeps Incomplete once the work date has passed, and every other status as sent", () => {
    expect(dayBadge({ status: "incomplete", isCurrentWorkDate: false })).toBe("incomplete");
    expect(dayBadge({ status: "notCheckedIn", isCurrentWorkDate: true })).toBe("notCheckedIn");
    expect(dayBadge({ status: "weekend", isCurrentWorkDate: false })).toBe("weekend");
  });
});

const half = (
  leaveHalf: "morning" | "afternoon" | null,
  otherHalf: "worked" | "absent" | "incomplete" | "pending" | null,
  workedMinutes = 0,
  isCurrentWorkDate = false,
) => ({ leaveHalf, otherHalf, workedMinutes, isCurrentWorkDate });

describe("halfDayText (ATT-27)", () => {
  it("names the leave half and how the other half went", () => {
    expect(halfDayText(half("morning", "worked", 245))).toBe("(morning) · worked 4 h 5 min");
    expect(halfDayText(half("afternoon", "absent"))).toBe("(afternoon) · absent");
    expect(halfDayText(half("morning", "incomplete"))).toBe("(morning) · incomplete");
  });

  it("reads the current work date as it stands", () => {
    expect(halfDayText(half("afternoon", "incomplete", 0, true))).toBe("(afternoon) · checked in");
    expect(halfDayText(half("afternoon", "pending", 0, true))).toBe("(afternoon) · not checked in");
    expect(halfDayText(half("morning", "pending", 90, true))).toBe("(morning) · worked 1 h 30 min");
  });

  it("is empty on a day without half-day leave", () => {
    expect(halfDayText(half(null, null, 480))).toBeNull();
  });
});
