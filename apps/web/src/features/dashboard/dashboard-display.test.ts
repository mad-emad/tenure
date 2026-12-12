import { describe, expect, it } from "vitest";
import type { LeaveCalendarEntry } from "@/lib/api/generated/model";
import {
  addDays,
  awayDays,
  celebrationText,
  requestHref,
  requestListHref,
  teamDayText,
  upcomingHolidays,
} from "./dashboard-display";

function entry(
  name: string,
  date: string,
  halves: LeaveCalendarEntry["halves"],
  status: LeaveCalendarEntry["status"] = "approved",
): LeaveCalendarEntry {
  return { employee: { id: name, name }, date, halves, status, requestId: `${name}-${date}` };
}

describe("addDays", () => {
  it("crosses months and years on wall dates", () => {
    expect(addDays("2026-12-29", 7)).toBe("2027-01-05");
    expect(addDays("2027-03-01", -1)).toBe("2027-02-28");
  });
});

describe("teamDayText (DASH-31)", () => {
  it("names a whole-day label", () => {
    expect(teamDayText({ status: "onLeave", leaveHalf: null, otherHalf: null })).toBe("On leave");
    expect(teamDayText({ status: "notCheckedIn", leaveHalf: null, otherHalf: null })).toBe(
      "Not checked in",
    );
  });

  it("combines a half-day leave with the other half's attendance", () => {
    expect(
      teamDayText({ status: "halfDayLeave", leaveHalf: "morning", otherHalf: "checkedIn" }),
    ).toBe("Half-day leave, morning · Checked in");
  });
});

describe("celebrationText (DASH-26)", () => {
  it("shows the day and month only", () => {
    expect(celebrationText("birthday", 1, 3)).toBe("Birthday · 3 Jan");
    expect(celebrationText("workAnniversary", 1, 2)).toBe("Work anniversary · 2 Jan");
  });
});

describe("request links", () => {
  it("opens each request's canonical page and each module's list", () => {
    expect(requestHref("leaveRequest", "a1")).toBe("/leave/requests/a1");
    expect(requestHref("attendanceCorrection", "a1")).toBe("/attendance/corrections/a1");
    expect(requestHref("resignation", "a1")).toBe("/exit");
    expect(requestListHref("employeeDocument")).toBe("/documents");
  });
});

describe("upcomingHolidays (DASH-24)", () => {
  it("keeps the next three from today on, in date order", () => {
    const holidays = ["2027-01-01", "2027-03-10", "2027-12-25", "2027-05-01", "2027-07-04"].map(
      (date) => ({ date, name: date, multiplier: 2 }),
    );
    expect(upcomingHolidays(holidays, "2027-03-10").map((h) => h.date)).toEqual([
      "2027-03-10",
      "2027-05-01",
      "2027-07-04",
    ]);
  });
});

describe("awayDays (DASH-33)", () => {
  it("groups approved leave from today to today + 6 by day, with the portion", () => {
    const days = awayDays(
      [
        entry("Bo", "2027-03-12", ["morning", "afternoon"]),
        entry("Ari", "2027-03-10", ["afternoon"]),
        entry("Cy", "2027-03-10", ["morning", "afternoon"], "waiting"),
        entry("Di", "2027-03-17", ["morning"]),
        entry("Ed", "2027-03-16", ["morning"]),
      ],
      "2027-03-10",
    );
    expect(days).toEqual([
      { date: "2027-03-10", people: [{ id: "Ari", name: "Ari", portion: "Afternoon" }] },
      { date: "2027-03-12", people: [{ id: "Bo", name: "Bo", portion: "Full day" }] },
      { date: "2027-03-16", people: [{ id: "Ed", name: "Ed", portion: "Morning" }] },
    ]);
  });
});
