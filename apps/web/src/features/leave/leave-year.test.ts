import { describe, expect, it } from "vitest";
import type { RequestListItem } from "@/lib/api/generated/model";
import { requestsOfYear, yearMonths } from "./leave-year";

const request = (overrides: Partial<RequestListItem>): RequestListItem => ({
  id: "r1",
  employee: { id: "e1", name: "Lina Haddad" },
  policy: { id: "p1", name: "Annual leave", color: "blue", type: "paid" },
  startDate: "2026-12-30",
  endDate: "2027-01-04",
  firstDay: "2026-12-30",
  days: 3,
  status: "approved",
  createdAt: "2026-12-01T09:00:00Z",
  employmentEndsOn: null,
  ...overrides,
});

describe("requestsOfYear", () => {
  it("keeps the live requests that touch the year, earliest first", () => {
    const rows = [
      request({ id: "late", startDate: "2027-05-03", endDate: "2027-05-04" }),
      request({ id: "across" }),
      request({ id: "rejected", status: "rejected" }),
      request({ id: "cancelled", status: "cancelled" }),
      request({ id: "before", startDate: "2026-02-02", endDate: "2026-02-03" }),
    ];
    expect(requestsOfYear(rows, 2027).map((row) => row.id)).toEqual(["across", "late"]);
  });
});

describe("yearMonths", () => {
  const months = yearMonths({
    year: 2027,
    today: "2027-01-05",
    requests: [request({})],
    holidays: [{ date: "2027-01-22", name: "Volunteer Day" }],
    workingDays: ["monday", "tuesday", "wednesday", "thursday", "friday"],
  });

  it("lays out twelve months, Monday first", () => {
    expect(months.map((month) => month.days.length)).toEqual([
      31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31,
    ]);
    // 1 January 2027 is a Friday.
    expect(months[0]?.offset).toBe(4);
    expect(months[0]?.name).toBe("Jan");
  });

  it("marks today, weekends, holidays and the end of a run that began last year", () => {
    const january = months[0]?.days ?? [];
    expect(january[0]?.leave).toMatchObject({ starts: false, ends: false });
    expect(january[3]?.leave).toMatchObject({ starts: false, ends: true });
    expect(january[4]).toMatchObject({ today: true, past: false, leave: null });
    expect(january[1]?.working).toBe(false);
    expect(january[21]?.holiday).toBe("Volunteer Day");
  });
});
