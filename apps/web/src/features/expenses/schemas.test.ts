import { describe, expect, it } from "vitest";
import {
  expenseApprovalSchema,
  expenseCategorySchema,
  expenseRejectionSchema,
  expenseRequestSchema,
} from "./schemas";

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
  it("normalizes a cleared optional date value to an empty string", () => {
    const data = expenseRequestSchema.parse({
      ...valid,
      items: valid.items.map((item) => ({ ...item, values: [{ fieldId: id, value: null }] })),
    });
    expect(data.items[0]?.values).toEqual([{ fieldId: id, value: "" }]);
  });

  it("asks for an amount when the number control is cleared", () => {
    const result = expenseRequestSchema.safeParse({
      ...valid,
      items: valid.items.map((item) => ({ ...item, amount: null })),
    });
    expect(result.error?.issues).toMatchObject([
      { path: ["items", 0, "amount"], message: "Enter an amount." },
    ]);
  });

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

describe("expense decisions", () => {
  it("allows a blank approval note and trims it", () => {
    expect(expenseApprovalSchema.parse({ note: "  " })).toEqual({ note: "" });
    expect(expenseApprovalSchema.safeParse({ note: "a".repeat(501) }).success).toBe(false);
  });

  it("requires a reason for rejection", () => {
    expect(expenseRejectionSchema.safeParse({ reason: " " }).error?.issues).toMatchObject([
      { path: ["reason"], message: "Enter a reason." },
    ]);
    expect(expenseRejectionSchema.parse({ reason: "  Duplicate  " }).reason).toBe("Duplicate");
  });
});
