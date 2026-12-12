import { describe, expect, it } from "vitest";
import { checklistLines, nextTick } from "./checklist";

describe("nextTick", () => {
  it("ticks the first eight lines every 400 ms while the server works", () => {
    expect(nextTick(0, false)).toBe(400);
    expect(nextTick(7, false)).toBe(400);
  });

  it("holds the last line until the server answers", () => {
    expect(nextTick(8, false)).toBeNull();
  });

  it("catches up every 100 ms once the server has answered", () => {
    expect(nextTick(3, true)).toBe(100);
    expect(nextTick(8, true)).toBe(100);
    expect(nextTick(checklistLines.length, true)).toBeNull();
  });
});
