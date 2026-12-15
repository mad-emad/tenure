import { describe, expect, it } from "vitest";
import { checklistLines, nextTick } from "./checklist";

describe("nextTick", () => {
  it("has eight lines", () => {
    expect(checklistLines).toHaveLength(8);
  });

  it("ticks every line but the last every 400 ms while the server works", () => {
    expect(nextTick(0, false)).toBe(400);
    expect(nextTick(6, false)).toBe(400);
  });

  it("holds the last line until the server answers", () => {
    expect(nextTick(7, false)).toBeNull();
  });

  it("catches up every 100 ms once the server has answered", () => {
    expect(nextTick(3, true)).toBe(100);
    expect(nextTick(7, true)).toBe(100);
    expect(nextTick(checklistLines.length, true)).toBeNull();
  });
});
