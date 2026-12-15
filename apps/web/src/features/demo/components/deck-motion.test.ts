import { describe, expect, it } from "vitest";
import { glide, release, type Spring, springStep } from "./deck-motion";

// Runs a spring from `start` toward 1 for `seconds`, returning every position it passed.
function run(spring: Spring, start: [number, number], seconds: number): number[] {
  let state = start;
  const path: number[] = [];
  for (let t = 0; t < seconds; t += 1 / 240) {
    state = springStep(state, 1, spring, 1 / 240);
    path.push(state[0]);
  }
  return path;
}

describe("springStep", () => {
  it("brings the deck's own turn to the next card without overshoot", () => {
    const path = run(glide, [0, 0], 1.5);
    expect(Math.max(...path)).toBeLessThanOrEqual(1);
    expect(path.at(-1)).toBeCloseTo(1, 2);
  });

  it("lands most of a turn within the first 0.6 seconds", () => {
    const path = run(glide, [0, 0], 0.6);
    expect(path.at(-1)).toBeGreaterThan(0.9);
  });

  it("settles a release with only a slight overshoot", () => {
    const path = run(release, [0.6, 3], 1.5);
    expect(Math.max(...path)).toBeLessThan(1.05);
    expect(path.at(-1)).toBeCloseTo(1, 2);
  });
});
