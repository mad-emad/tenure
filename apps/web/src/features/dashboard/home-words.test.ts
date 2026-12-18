import { describe, expect, it } from "vitest";
import type { TodayResponse } from "@/lib/api/generated/model";
import { dayFigure, dayLine } from "./home-words";

const shift = { startTime: "09:00:00", endTime: "17:00:00", fullDayMinutes: 480 };

const today = (over: Partial<TodayResponse>): TodayResponse => ({
  workDate: "2026-12-18",
  state: "notCheckedIn",
  nextAction: "checkIn",
  workedMinutes: 0,
  holiday: null,
  punches: [],
  ...over,
});

const checkIn = {
  id: "p1",
  kind: "checkIn" as const,
  occurredAt: "2026-12-18T09:00:00Z",
  localDate: "2026-12-18",
  localTime: "09:00:00",
  source: "self" as const,
};

describe("dayLine", () => {
  it("says the shift's hours before the first check-in", () => {
    expect(dayLine(today({}), shift, "UTC")).toBe(
      "You have not checked in yet. Your shift runs 9:00 AM to 5:00 PM.",
    );
  });

  it("says when the person checked in and when the shift ends", () => {
    expect(dayLine(today({ state: "checkedIn", punches: [checkIn] }), shift, "UTC")).toBe(
      "You checked in at 9:00 AM. The shift ends at 5:00 PM.",
    );
  });

  it("names the holiday", () => {
    const holiday = { name: "Founders' Day", multiplier: 2 };
    expect(dayLine(today({ state: "holiday", holiday }), shift, "UTC")).toBe(
      "Today is Founders' Day. You can still check in if you work.",
    );
  });

  it("leaves the shift out when none is in force", () => {
    expect(dayLine(today({}), null, "UTC")).toBe("You have not checked in yet.");
  });
});

describe("dayFigure", () => {
  it("shows the clock before the first check-in", () => {
    expect(dayFigure(today({}), shift, new Date("2026-12-18T08:05:00Z"), "UTC")).toEqual({
      figure: "8:05 AM",
      note: "Not checked in",
    });
  });

  it("counts the open session up to now, against the full day", () => {
    const now = new Date("2026-12-18T11:30:00Z");
    expect(dayFigure(today({ state: "checkedIn", punches: [checkIn] }), shift, now, "UTC")).toEqual(
      { figure: "2 h 30 min", note: "of 8 h, checked in" },
    );
  });

  it("shows the state alone on a day with nothing to record", () => {
    const now = new Date("2026-12-18T11:30:00Z");
    expect(dayFigure(today({ state: "onLeave", nextAction: "none" }), shift, now, "UTC")).toEqual({
      figure: "On leave",
      note: "Nothing to record today",
    });
  });
});
