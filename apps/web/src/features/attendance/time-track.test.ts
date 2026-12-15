import { describe, expect, it } from "vitest";
import type { DayResponse, PunchResponse } from "@/lib/api/generated/model";
import { clockTime, dayTrack, minuteOfDay, zoneNowMinute } from "./time-track";

const shift = {
  name: "Day shift",
  since: "2026-01-01",
  fullDayMinutes: 480,
  halfDayMinutes: 240,
  startTime: "09:00:00",
  endTime: "17:00:00",
};

function punch(
  kind: PunchResponse["kind"],
  localTime: string,
  localDate = "2026-12-11",
): PunchResponse {
  return {
    id: `${kind}-${localDate}-${localTime}`,
    kind,
    occurredAt: `${localDate}T${localTime}Z`,
    localDate,
    localTime,
    source: "self",
  };
}

function day(over: Partial<DayResponse> = {}): DayResponse {
  return {
    date: "2026-12-11",
    status: "present",
    workedMinutes: 0,
    isCurrentWorkDate: false,
    leaveHalf: null,
    otherHalf: null,
    holiday: null,
    punches: [],
    ...over,
  };
}

describe("dayTrack", () => {
  it("draws the shift as a band and a session as a segment, in whole hours with air", () => {
    const track = dayTrack(
      day({ punches: [punch("checkIn", "09:14:00"), punch("checkOut", "17:44:00")] }),
      shift,
      null,
    );
    expect(track).toMatchObject({
      from: 8 * 60,
      to: 19 * 60,
      band: { from: 9 * 60, to: 17 * 60 },
      ticks: [9 * 60, 12 * 60, 15 * 60, 18 * 60],
    });
    expect(track?.segments).toEqual([{ key: "checkIn-2026-12-11-09:14:00", from: 554, to: 1064 }]);
  });

  it("leaves a check-in without its check-out open, and ends it now on the running day", () => {
    const open = day({ status: "incomplete", punches: [punch("checkIn", "09:02:00")] });
    expect(dayTrack(open, shift, null)?.segments[0]?.to).toBeNull();
    expect(dayTrack(open, shift, 11 * 60)?.segments[0]?.to).toBe(660);
  });

  it("has no band on a day the shift does not cover, and counts on past midnight", () => {
    const track = dayTrack(
      day({
        status: "weekend",
        punches: [punch("checkIn", "22:10:00"), punch("checkOut", "01:20:00", "2026-12-12")],
      }),
      shift,
      null,
    );
    expect(track?.band).toBeNull();
    expect(track?.segments[0]).toMatchObject({ from: 1330, to: 1520 });
    expect(track?.to).toBe(26 * 60);
  });

  it("is null on a day with neither a shift window nor a punch", () => {
    expect(dayTrack(day({ status: "weekend" }), shift, null)).toBeNull();
    expect(dayTrack(day({ status: "absent" }), null, null)).toBeNull();
    expect(dayTrack(day({ status: "absent" }), shift, null)?.segments).toEqual([]);
  });
});

describe("clock helpers", () => {
  it("reads a time of day and writes one back, wrapping past midnight", () => {
    expect(minuteOfDay("09:05:00")).toBe(545);
    expect(clockTime(545)).toBe("09:05");
    expect(clockTime(25 * 60)).toBe("01:00");
  });

  it("gives the minute now in a zone, counted from the work date", () => {
    const now = new Date("2026-12-11T12:30:00Z");
    expect(zoneNowMinute("UTC", "2026-12-11", now)).toBe(750);
    expect(zoneNowMinute("Asia/Dubai", "2026-12-11", now)).toBe(990);
    expect(zoneNowMinute("UTC", "2026-12-10", now)).toBe(24 * 60 + 750);
  });
});
