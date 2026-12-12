import { describe, expect, it } from "vitest";
import type { LeaveCalendarCalendarResponse } from "@/lib/api/generated/model";
import { calendarRows, datesBetween, monthRange, shiftMonth } from "./team-calendar";

describe("monthRange", () => {
  it("defaults to today's month and ignores a malformed parameter", () => {
    expect(monthRange(null, "2027-03-10")).toEqual({
      month: "2027-03",
      from: "2027-03-01",
      to: "2027-03-31",
    });
    expect(monthRange("2027-13", "2027-03-10").month).toBe("2027-03");
  });

  it("ends February on the 28th or the 29th", () => {
    expect(monthRange("2027-02", "2027-03-10").to).toBe("2027-02-28");
    expect(monthRange("2028-02", "2027-03-10").to).toBe("2028-02-29");
  });
});

describe("shiftMonth", () => {
  it("moves across years", () => {
    expect(shiftMonth("2027-01", -1)).toBe("2026-12");
    expect(shiftMonth("2026-12", 1)).toBe("2027-01");
  });
});

describe("datesBetween", () => {
  it("lists every date of the range", () => {
    expect(datesBetween("2027-02-27", "2027-03-02")).toEqual([
      "2027-02-27",
      "2027-02-28",
      "2027-03-01",
      "2027-03-02",
    ]);
  });
});

describe("calendarRows (DASH-34)", () => {
  const ari = { id: "a", name: "Ari" };
  const bo = { id: "b", name: "Bo" };
  const gone = { id: "g", name: "Gil" };
  const data: LeaveCalendarCalendarResponse = {
    leave: [
      {
        employee: ari,
        date: "2027-03-02",
        halves: ["morning"],
        status: "approved",
        requestId: "1",
      },
      {
        employee: ari,
        date: "2027-03-02",
        halves: ["afternoon"],
        status: "waiting",
        requestId: "2",
      },
      { employee: ari, date: "2027-03-03", halves: ["morning"], status: "waiting", requestId: "2" },
      {
        employee: gone,
        date: "2027-03-01",
        halves: ["morning", "afternoon"],
        status: "approved",
        requestId: "3",
      },
    ],
    holidays: [{ employee: bo, date: "2027-03-04", name: "Founders' Day" }],
  };

  it("shows approved leave, waiting leave as requested, and holidays per person", () => {
    const rows = calendarRows([bo, ari], data);
    expect(rows.map((row) => row.name)).toEqual(["Ari", "Bo", "Gil"]);
    const [first, second, third] = rows;
    expect(first?.cells.get("2027-03-02")).toEqual({ kind: "leave", portion: "morning" });
    expect(first?.cells.get("2027-03-03")).toEqual({ kind: "requested" });
    expect(second?.cells.get("2027-03-04")).toEqual({ kind: "holiday", name: "Founders' Day" });
    expect(third?.cells.get("2027-03-01")).toEqual({ kind: "leave", portion: "full" });
  });
});
