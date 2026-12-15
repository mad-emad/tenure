import { describe, expect, it } from "vitest";
import { settle } from "./deck-pointer";

describe("settle", () => {
  it("goes on to the card it was heading for after a drag of a quarter of a card or less", () => {
    expect(settle(2, 0.2, 0)).toBe(2);
    expect(settle(2, -0.2, 0)).toBe(2);
  });

  it("moves one card for a slow drag past a quarter of a card", () => {
    expect(settle(2, 0.4, 0)).toBe(3);
    expect(settle(2, -0.4, 0)).toBe(1);
  });

  it("moves one card for a short flick", () => {
    expect(settle(2, 0.1, 0.003)).toBe(3);
    expect(settle(2, -0.1, -0.003)).toBe(1);
  });

  it("moves one past where the deck was heading when a drag catches it mid-settle", () => {
    expect(settle(1, 0.41, 0)).toBe(2);
    expect(settle(-1, -0.3, -0.003)).toBe(-2);
  });

  it("rests on the nearest card after a long drag", () => {
    expect(settle(2, 2.1, 0.003)).toBe(4);
  });
});
