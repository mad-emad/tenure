import { describe, expect, it } from "vitest";
import { formatMonthYear, formatPercentage, loanStatuses } from "./labels";

describe("compensation labels", () => {
  it("formats a month start as full English month and year in UTC (COMP-30)", () => {
    expect(formatMonthYear("2026-12-01")).toBe("December 2026");
    expect(formatMonthYear("2027-01-01")).toBe("January 2027");
  });

  it("formats percentages dropping trailing zeros (COMP-32)", () => {
    expect(formatPercentage(10)).toBe("10%");
    expect(formatPercentage(7.5)).toBe("7.5%");
    expect(formatPercentage(12.25)).toBe("12.25%");
  });

  it("maps every loan status to a shared status key", () => {
    expect(Object.keys(loanStatuses)).toEqual([
      "waiting",
      "approved",
      "paidOut",
      "completed",
      "rejected",
    ]);
  });
});
