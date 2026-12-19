import { describe, expect, it } from "vitest";
import { facePosition } from "./face";

describe("facePosition", () => {
  it("puts the first person at the sheet's top corner and the last at its far corner", () => {
    expect(facePosition(1)).toBe("0.000% 0.000%");
    expect(facePosition(56)).toBe("100.000% 100.000%");
  });

  it("follows the roster's order, so a gap in the numbers leaves no hole on the sheet", () => {
    // The eighth person is #13 and the ninth #14 (#3, #5, #6, #11 and #12 have no person).
    expect(facePosition(13)).toBe("100.000% 0.000%");
    expect(facePosition(14)).toBe("0.000% 25.000%");
  });

  it("keeps a number without a picture on the sheet", () => {
    expect(facePosition(3)).toBe(facePosition(1));
    expect(facePosition(52)).toBe(facePosition(1));
    expect(facePosition(99)).toBe(facePosition(1));
  });
});
