import { describe, expect, it } from "vitest";
import { isLandingDesign, landingDesigns } from "./designs";

describe("the landing designs being compared", () => {
  it("are five, numbered from 1", () => {
    expect(landingDesigns.map(({ id }) => id)).toEqual(["1", "2", "3", "4", "5"]);
  });

  it("knows a design's number from anything else in the address", () => {
    expect(isLandingDesign("3")).toBe(true);
    expect(isLandingDesign("6")).toBe(false);
    expect(isLandingDesign("current")).toBe(false);
  });
});
