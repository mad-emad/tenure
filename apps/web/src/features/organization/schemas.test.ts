import { describe, expect, it } from "vitest";
import { departmentSchema } from "./schemas";

describe("departmentSchema", () => {
  it("ORG-20 trims the name", () => {
    expect(departmentSchema.parse({ name: "  Research ", description: "" }).name).toBe("Research");
  });

  it("ORG-20 rejects a name of only spaces", () => {
    expect(departmentSchema.safeParse({ name: "   ", description: "" }).success).toBe(false);
  });

  it("ORG-20 rejects a description over 500 characters", () => {
    const description = "a".repeat(501);
    expect(departmentSchema.safeParse({ name: "Research", description }).success).toBe(false);
  });
});
