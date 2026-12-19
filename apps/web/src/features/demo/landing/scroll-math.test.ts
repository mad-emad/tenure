import { describe, expect, it } from "vitest";
import { pinned, segment, stepOf, travel } from "./scroll-math";

describe("travel", () => {
  it("runs from 0 as the box enters to 1 as it leaves", () => {
    expect(travel(800, 400, 800)).toBe(0);
    expect(travel(200, 400, 800)).toBe(0.5);
    expect(travel(-400, 400, 800)).toBe(1);
  });

  it("stays inside 0..1 before and after", () => {
    expect(travel(5000, 400, 800)).toBe(0);
    expect(travel(-5000, 400, 800)).toBe(1);
  });
});

describe("pinned", () => {
  it("runs over the scroll that the pinned content stays put", () => {
    expect(pinned(0, 2400, 800)).toBe(0);
    expect(pinned(-800, 2400, 800)).toBe(0.5);
    expect(pinned(-1600, 2400, 800)).toBe(1);
  });

  it("is all or nothing for a box no taller than the viewport", () => {
    expect(pinned(10, 600, 800)).toBe(0);
    expect(pinned(-10, 600, 800)).toBe(1);
  });
});

describe("segment", () => {
  it("stretches one beat of the scroll back to 0..1", () => {
    expect(segment(0.2, 0.25, 0.75)).toBe(0);
    expect(segment(0.5, 0.25, 0.75)).toBe(0.5);
    expect(segment(0.9, 0.25, 0.75)).toBe(1);
  });
});

describe("stepOf", () => {
  it("names the step a progress falls in and never runs past the last", () => {
    expect(stepOf(0, 4)).toBe(0);
    expect(stepOf(0.49, 4)).toBe(1);
    expect(stepOf(0.5, 4)).toBe(2);
    expect(stepOf(1, 4)).toBe(3);
  });
});
