import { describe, expect, it } from "vitest";
import { isLandingDesign, landingDesigns } from "./designs";

describe("the picked landing design", () => {
  it("is number 1", () => {
    expect(landingDesigns.map(({ id }) => id)).toEqual(["1"]);
  });

  it("knows a design's number from anything else in the address", () => {
    expect(isLandingDesign("1")).toBe(true);
    expect(isLandingDesign("2")).toBe(false);
    expect(isLandingDesign("current")).toBe(false);
  });
});
