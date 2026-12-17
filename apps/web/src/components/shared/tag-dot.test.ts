import { describe, expect, it } from "vitest";
import { tagColorOf, tagColors } from "./tag-dot";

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
