import { describe, expect, it } from "vitest";
import { backdropOpacity, drawerOffset, drawerRelease, releaseVelocity } from "./drawer-release";

describe("drawerRelease", () => {
  it("closes once dragged past a quarter of the height", () => {
    expect(drawerRelease({ offset: 100, height: 400, velocity: 0 })).toBe("dismiss");
    expect(drawerRelease({ offset: 99, height: 400, velocity: 0 })).toBe("settle");
  });

  it("closes on a fast downward flick, however short", () => {
    expect(drawerRelease({ offset: 12, height: 400, velocity: 0.5 })).toBe("dismiss");
    expect(drawerRelease({ offset: 12, height: 400, velocity: 0.49 })).toBe("settle");
  });

  it("springs back when pushed back up fast, even past the threshold", () => {
    expect(drawerRelease({ offset: 200, height: 400, velocity: -0.6 })).toBe("settle");
  });

  it("springs back from its resting place or above, whatever the speed", () => {
    expect(drawerRelease({ offset: 0, height: 400, velocity: 2 })).toBe("settle");
    expect(drawerRelease({ offset: -20, height: 400, velocity: 1 })).toBe("settle");
  });
});

describe("drawerOffset", () => {
  it("follows the finger 1:1 downward", () => {
    expect(drawerOffset(0)).toBe(0);
    expect(drawerOffset(137)).toBe(137);
  });

  it("resists upward and never passes the stretch", () => {
    expect(drawerOffset(-10)).toBeLessThan(0);
    expect(drawerOffset(-10)).toBeGreaterThan(-10);
    expect(drawerOffset(-100)).toBeCloseTo(-25.6, 1);
    expect(drawerOffset(-10_000)).toBeGreaterThan(-48);
  });
});

describe("backdropOpacity", () => {
  it("fades with the drawer and stays full at rest or above", () => {
    expect(backdropOpacity(0, 400)).toBe(1);
    expect(backdropOpacity(-30, 400)).toBe(1);
    expect(backdropOpacity(100, 400)).toBe(0.75);
    expect(backdropOpacity(600, 400)).toBe(0);
  });
});

describe("releaseVelocity", () => {
  it("measures the last 100 ms only", () => {
    const samples = [
      { time: 0, y: 0 },
      { time: 400, y: 10 },
      { time: 450, y: 30 },
      { time: 500, y: 60 },
    ];
    expect(releaseVelocity(samples)).toBeCloseTo(0.5);
  });

  it("is still when the finger rested before letting go, or without samples", () => {
    expect(releaseVelocity([])).toBe(0);
    expect(releaseVelocity([{ time: 0, y: 40 }])).toBe(0);
    expect(
      releaseVelocity([
        { time: 0, y: 0 },
        { time: 300, y: 80 },
      ]),
    ).toBe(0);
  });
});
