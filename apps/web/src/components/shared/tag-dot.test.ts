import { describe, expect, it } from "vitest";
import { tagColorOf, tagColors, tagColorsFor } from "./tag-dot";

// A department has no stored colour, so its badge takes one from its name.
describe("tagColorOf", () => {
  it("gives a name the same colour every time, whatever its case or padding", () => {
    expect(tagColorOf("Engineering")).toBe(tagColorOf("  engineering "));
    expect(tagColors).toContain(tagColorOf("People Operations"));
  });

  it("spreads different names over more than one colour", () => {
    const names = ["Engineering", "Design", "Finance", "Sales", "Support", "Marketing"];
    expect(new Set(names.map(tagColorOf)).size).toBeGreaterThan(2);
  });
});

// When every department is known, each one gets a colour of its own.
describe("tagColorsFor", () => {
  it("gives every name of a set its own colour while colours last", () => {
    const names = ["Sales", "Engineering", "Finance", "Customer Support", "Product and Design"];
    const colors = tagColorsFor(names);
    expect(new Set(colors.values()).size).toBe(names.length);
  });

  it("does not depend on the order the names arrive in", () => {
    const one = tagColorsFor(["Sales", "Finance", "Engineering"]);
    const other = tagColorsFor(["Engineering", "Sales", "Finance", "Sales"]);
    expect([...one]).toEqual([...other]);
  });

  it("starts over once all eight colours are in use", () => {
    const names = ["a", "b", "c", "d", "e", "f", "g", "h", "i"];
    const colors = tagColorsFor(names);
    expect(new Set(colors.values()).size).toBe(tagColors.length);
    expect(colors.get("i")).toBe(colors.get("a"));
  });
});
