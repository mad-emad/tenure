import { describe, expect, it } from "vitest";
import { gaugeMarks } from "./day-gauge";

const count = (marks: string[], tone: string) => marks.filter((mark) => mark === tone).length;

describe("gaugeMarks", () => {
  it("starts with what is available and runs out from the far end", () => {
    const marks = gaugeMarks({ taken: 2, booked: 1, waiting: 1, availableNow: 4 });
    expect(marks).toHaveLength(40);
    expect(["available", "waiting", "booked", "taken"].map((tone) => count(marks, tone))).toEqual([
      20, 5, 5, 10,
    ]);
    expect(marks[0]).toBe("available");
    expect(marks.at(-1)).toBe("taken");
  });

  it("draws an empty track when nothing is left to count, and never counts a negative", () => {
    expect(count(gaugeMarks({ taken: 0, booked: 0, waiting: 0, availableNow: -2 }), "taken")).toBe(
      40,
    );
  });
});
