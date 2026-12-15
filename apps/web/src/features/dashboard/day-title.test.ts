import { describe, expect, it } from "vitest";
import { dayTitle } from "./day-title";

describe("dayTitle", () => {
  it("names a holiday and a weekend beside the date", () => {
    expect(dayTitle("Dec 10", "holiday")).toBe("Dec 10 (Holiday)");
    expect(dayTitle("Dec 12", "weekend")).toBe("Dec 12 (Weekend)");
  });

  it("leaves a working day as its date", () => {
    expect(dayTitle("Dec 11", null)).toBe("Dec 11");
  });
});
