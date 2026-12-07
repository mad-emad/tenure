import { describe, expect, it } from "vitest";
import { asText, numberFieldValue } from "./field";

// 10-interface.md UI-46: a number field never shows or stores `NaN`.

describe("the number field", () => {
  it("stores null for an empty or unreadable entry", () => {
    expect(numberFieldValue({ value: "", valueAsNumber: Number.NaN })).toBeNull();
    expect(numberFieldValue({ value: "1e", valueAsNumber: Number.NaN })).toBeNull();
  });

  it("stores the number of a readable entry", () => {
    expect(numberFieldValue({ value: "12.5", valueAsNumber: 12.5 })).toBe(12.5);
    expect(numberFieldValue({ value: "0", valueAsNumber: 0 })).toBe(0);
  });

  it("shows NaN as empty and other numbers as written", () => {
    expect(asText(Number.NaN)).toBe("");
    expect(asText(0)).toBe("0");
    expect(asText(12.5)).toBe("12.5");
    expect(asText(null)).toBe("");
  });
});
