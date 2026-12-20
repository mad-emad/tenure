import { describe, expect, it } from "vitest";
import {
  formatCount,
  formatCountry,
  formatCurrencyName,
  formatDate,
  formatDateRange,
  formatDateTime,
  formatDays,
  formatHolidayWork,
  formatHours,
  formatMoney,
  formatMonth,
  formatDayMonth,
  formatShortDate,
  formatRelative,
  formatTime,
} from "./format";

// 10-interface.md UI-34: `en-US`, the Organization's time zone and currency.
const zone = "America/New_York";

// Intl puts thin spaces around the dash.
const range = (start: string, end: string) =>
  formatDateRange(start, end, zone).replaceAll(" ", " ");

describe("dates and times", () => {
  it("formats a calendar date without shifting it", () => {
    expect(formatDate("2026-09-30", "Pacific/Kiritimati")).toBe("Sep 30, 2026");
    expect(formatDate("2026-09-30", "Pacific/Pago_Pago")).toBe("Sep 30, 2026");
  });

  it("formats an instant in the Organization's zone", () => {
    expect(formatDate("2026-10-01T02:00:00Z", zone)).toBe("Sep 30, 2026");
  });

  it("shortens a range that shares month or year", () => {
    expect(range("2026-09-28", "2026-10-02")).toBe("Sep 28 – Oct 2, 2026");
    expect(range("2026-09-28", "2026-09-30")).toBe("Sep 28 – 30, 2026");
  });

  it("formats times of day and instants", () => {
    expect(formatTime("09:05:00", zone)).toBe("9:05 AM");
    expect(formatTime("17:30", zone)).toBe("5:30 PM");
    expect(formatTime("2026-09-30T13:05:00Z", zone)).toBe("9:05 AM");
  });

  it("formats a date and time", () => {
    expect(formatDateTime("2026-09-30T13:05:00Z", zone)).toBe("Sep 30, 2026, 9:05 AM");
  });

  it("is relative up to seven days, then the date", () => {
    const now = new Date("2026-09-30T12:00:00Z");
    expect(formatRelative("2026-09-30T09:00:00Z", zone, now)).toBe("3 hours ago");
    expect(formatRelative("2026-09-29T12:00:00Z", zone, now)).toBe("yesterday");
    // 44 hours before 8 AM on Sep 30 in New York is noon on Sep 28: two dates back.
    expect(formatRelative("2026-09-28T16:00:00Z", zone, now)).toBe("2 days ago");
    expect(formatRelative("2026-09-30T11:59:30Z", zone, now)).toBe("30 seconds ago");
    expect(formatRelative("2026-09-20T12:00:00Z", zone, now)).toBe("Sep 20, 2026");
  });
});

describe("numbers", () => {
  it("formats money with two decimals", () => {
    expect(formatMoney(4250, "USD")).toBe("$4,250.00");
    expect(formatMoney(12.5, "EUR")).toBe("€12.50");
  });

  it("formats hours worked", () => {
    expect(formatHours(450)).toBe("7 h 30 min");
    expect(formatHours(480)).toBe("8 h");
    expect(formatHours(45)).toBe("45 min");
    expect(formatHours(-30)).toBe("-30 min");
  });

  it("formats holiday work with its multiplier", () => {
    expect(formatHolidayWork(360, 1.5)).toBe("6 h × 1.50");
  });

  it("formats day counts", () => {
    expect(formatDays(0.5)).toBe("0.5 days");
    expect(formatDays(1)).toBe("1 day");
    expect(formatDays(1.6667)).toBe("1.67 days");
    expect(formatDays(3)).toBe("3 days");
    expect(formatDays(0.999)).toBe("1 day");
    expect(formatDays(-1)).toBe("-1 day");
  });

  it("formats counts, countries and currency names", () => {
    expect(formatCount(1, "person", "people")).toBe("1 person");
    expect(formatCount(3, "person", "people")).toBe("3 people");
    expect(formatCountry("de")).toBe("Germany");
    expect(formatCurrencyName("USD")).toBe("US Dollar");
  });
});

it("formats a year and month without time-zone shifts", () => {
  expect(formatMonth("2027-01")).toBe("Jan 2027");
  expect(formatMonth("2027-12")).toBe("Dec 2027");
});

it("formats a date without its year and a day and month with none", () => {
  expect(formatShortDate("2027-12-12", "UTC")).toBe("Dec 12");
  expect(formatDayMonth(1, 3)).toBe("Jan 3");
  expect(formatDayMonth(2, 29)).toBe("Feb 29");
});
