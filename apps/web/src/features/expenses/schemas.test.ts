import { describe, expect, it } from "vitest";
import { expenseCategorySchema, expenseRequestSchema } from "./schemas";

const id = "9d31e567-3fa2-4a5c-8452-7443aa752558";
const valid = {
  title: "Travel",
  items: [
    {
      title: "Train",
      categoryId: id,
      spentOn: "2026-04-02",
      amount: 25.5,
      values: [],
      billNumber: "",
      details: "",
    },
  ],
};

describe("expense request fields", () => {
  it("requires at least one item and allows at most two decimals", () => {
    expect(expenseRequestSchema.safeParse(valid).success).toBe(true);
    expect(expenseRequestSchema.safeParse({ ...valid, items: [] }).success).toBe(false);
    expect(
      expenseRequestSchema.safeParse({
        ...valid,
        items: valid.items.map((item) => ({ ...item, amount: 10.005 })),
      }).success,
    ).toBe(false);
  });
});

describe("expense category fields", () => {
  const category = { name: "Travel", description: "", icon: "train", color: "blue", fields: [] };
  it("allows the fixed icon and colour options", () => {
    expect(expenseCategorySchema.safeParse(category).success).toBe(true);
    expect(expenseCategorySchema.safeParse({ ...category, icon: "unknown" }).success).toBe(false);
    expect(expenseCategorySchema.safeParse({ ...category, color: "unknown" }).success).toBe(false);
  });
});
