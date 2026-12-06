import { describe, expect, it } from "vitest";
import { fromIsoDate, joinDateTime, splitDateTime, toIsoDate } from "./date-values";

describe("calendar dates", () => {
  it("round-trips a local day without shifting it", () => {
    const date = fromIsoDate("2026-03-29");
    expect(date?.getDate()).toBe(29);
    expect(date === undefined ? "" : toIsoDate(date)).toBe("2026-03-29");
  });

  it("refuses text that is not a real date", () => {
    expect(fromIsoDate("2026-02-30")).toBeUndefined();
    expect(fromIsoDate("29/03/2026")).toBeUndefined();
    expect(fromIsoDate(null)).toBeUndefined();
  });
});

describe("date and time", () => {
  it("splits and joins a local date and time", () => {
    expect(splitDateTime("2026-09-30T09:05")).toEqual({ date: "2026-09-30", time: "09:05" });
    expect(splitDateTime("2026-09-30T09:05:00")).toEqual({ date: "2026-09-30", time: "09:05" });
    expect(splitDateTime(null)).toEqual({ date: "", time: "" });
    expect(joinDateTime("2026-09-30", "09:05")).toBe("2026-09-30T09:05");
  });

  it("is empty until a date is chosen and starts the day at midnight", () => {
    expect(joinDateTime("", "09:05")).toBeNull();
    expect(joinDateTime("2026-09-30", "")).toBe("2026-09-30T00:00");
  });
});
