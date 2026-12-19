import { describe, expect, it } from "vitest";
import { facePosition } from "./face";

describe("facePosition", () => {
  it("puts the first person at the sheet's top corner and the last at its far corner", () => {
    expect(facePosition(1)).toBe("0.000% 0.000%");
    expect(facePosition(56)).toBe("100.000% 100.000%");
  });

  it("wraps to the next row after eight people", () => {
    expect(facePosition(8)).toBe("100.000% 0.000%");
    expect(facePosition(9)).toBe("0.000% 16.667%");
  });

  it("keeps a number outside the roster on the sheet", () => {
    expect(facePosition(0)).toBe(facePosition(1));
    expect(facePosition(99)).toBe(facePosition(56));
  });
});
