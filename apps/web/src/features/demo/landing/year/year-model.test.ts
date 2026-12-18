import { describe, expect, it } from "vitest";
import { buildYear, describeDay, yearSpan } from "./year-model";

// A Friday, so the days around "today" are known.
const now = new Date(2026, 11, 18, 14, 30);

describe("the made-up year of landing design 2", () => {
  const model = buildYear(now);

  it("draws all 56 people, grouped by department", () => {
    expect(model.rows).toHaveLength(56);
    expect(model.groups.reduce((sum, group) => sum + group.count, 0)).toBe(56);
    expect(model.groups.map((group) => group.department)).toContain("Product & Design");
    for (const group of model.groups) {
      const rows = model.rows.slice(group.from, group.from + group.count);
      expect(rows.every((row) => row.person.department === group.department)).toBe(true);
    }
  });

  it("spans the days before and after today", () => {
    expect(model.length).toBe(yearSpan.before + yearSpan.after + 1);
    expect(model.today).toBe(yearSpan.before);
    expect(model.rows.every((row) => row.days.length === model.length)).toBe(true);
  });

  it("is the same picture on every visit", () => {
    expect(buildYear(now).rows.map((row) => row.days.join())).toEqual(
      model.rows.map((row) => row.days.join()),
    );
  });

  it("keeps weekends free for everyone who has joined", () => {
    // 18 December 2026 is a Friday, so the next day is a Saturday.
    for (const row of model.rows) {
      expect(["weekend", "none"]).toContain(row.days[model.today + 1]);
    }
  });

  it("leaves the days before someone joined empty", () => {
    const newcomer = model.rows.find((row) => row.person.name === "Oliver Bennett");
    expect(newcomer?.joinedAt).toBe(model.today - 6);
    expect(newcomer?.days.slice(0, model.today - 6).every((kind) => kind === "none")).toBe(true);
    expect(newcomer?.days[model.today - 6]).not.toBe("none");
  });

  it("shows no worked or sick day after today", () => {
    for (const row of model.rows) {
      const ahead = row.days.slice(model.today + 1);
      expect(ahead).not.toContain("work");
      expect(ahead).not.toContain("sick");
    }
  });

  it("marks the first of each month", () => {
    expect(model.months.length).toBeGreaterThanOrEqual(12);
    expect(model.months.map((month) => month.label)).toContain("Dec");
  });

  it("describes a cell in words", () => {
    expect(describeDay(model, 0, model.today + 1)).toBe("Sat 19 Dec, weekend");
    expect(describeDay(model, 99, 0)).toBeNull();
  });
});
