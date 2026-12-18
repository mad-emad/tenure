import { describe, expect, it } from "vitest";
import { cellAt, layoutYear } from "./year-draw";
import { buildYear } from "./year-model";

const model = buildYear(new Date(2026, 11, 18));

describe("the year picture's layout", () => {
  it("runs time across a wide screen, with room for the departments", () => {
    const layout = layoutYear(1360, model);
    expect(layout.horizontal).toBe(true);
    expect(layout.gutter).toBeGreaterThan(0);
    expect(layout.laneAt).toHaveLength(56);
    expect(layout.gutter + model.length * layout.cell).toBeCloseTo(1360);
  });

  it("turns on a phone: people across, days down, today first", () => {
    const layout = layoutYear(408, model);
    expect(layout.horizontal).toBe(false);
    expect(layout.height).toBe(model.length * layout.cell);
    const top = cellAt(layout, model, { x: layout.gutter + 1, y: 1 });
    expect(top).toEqual({ row: 0, day: model.length - 1 });
  });

  it("finds the person and day under a point, and nothing outside the cells", () => {
    const layout = layoutYear(1360, model);
    const point = { x: layout.gutter + layout.cell * 10.5, y: layout.axis + 1 };
    expect(cellAt(layout, model, point)).toEqual({ row: 0, day: 10 });
    expect(cellAt(layout, model, { x: 4, y: layout.axis + 1 })).toBeNull();
    expect(cellAt(layout, model, { x: layout.gutter + 20, y: 2 })).toBeNull();
  });
});
