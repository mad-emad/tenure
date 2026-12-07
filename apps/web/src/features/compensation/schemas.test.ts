import { describe, expect, it } from "vitest";
import {
  addComponentAssignmentSchema,
  approveLoanSchema,
  hasAtMostTwoDecimals,
  loanSchema,
  loanTypeSchema,
  payStructureSchema,
  rejectLoanSchema,
  salaryComponentSchema,
  updateComponentAssignmentSchema,
} from "./schemas";

describe("compensation schemas", () => {
  it("accepts exact two-decimal values despite binary floating-point representation", () => {
    expect(hasAtMostTwoDecimals(19.99)).toBe(true);
    expect(hasAtMostTwoDecimals(0.29)).toBe(true);
    expect(hasAtMostTwoDecimals(3333.33)).toBe(true);
    expect(hasAtMostTwoDecimals(9_999_999_999.99)).toBe(true);
    expect(hasAtMostTwoDecimals(1.005)).toBe(false);
    expect(hasAtMostTwoDecimals(0.001)).toBe(false);
  });

  it("validates salary components (COMP-01)", () => {
    expect(
      salaryComponentSchema.safeParse({
        name: "Housing allowance",
        description: "Monthly housing support",
        kind: "earning",
        isActive: true,
      }).success,
    ).toBe(true);

    expect(
      salaryComponentSchema.safeParse({
        name: "   ",
        description: "",
        kind: "earning",
        isActive: true,
      }).success,
    ).toBe(false);
  });

  it("validates pay structures: basic salary >= 0.00 and two decimals (COMP-10)", () => {
    expect(
      payStructureSchema.safeParse({ basicSalary: 0, paymentMethod: "bankTransfer" }).success,
    ).toBe(true);
    expect(payStructureSchema.safeParse({ basicSalary: -1, paymentMethod: "cash" }).success).toBe(
      false,
    );
    expect(payStructureSchema.safeParse({ basicSalary: null, paymentMethod: "cash" }).success).toBe(
      false,
    );
    expect(
      payStructureSchema.safeParse({ basicSalary: 100.123, paymentMethod: "cash" }).success,
    ).toBe(false);
  });

  it("validates component assignments and zeroes out the unused figure (COMP-11, X-14)", () => {
    const flat = addComponentAssignmentSchema.safeParse({
      salaryComponentId: "c1",
      calculation: "flat",
      amount: 800,
      percentage: 10,
    });
    expect(flat.success).toBe(true);
    if (flat.success) {
      expect(flat.data).toEqual({
        salaryComponentId: "c1",
        calculation: "flat",
        amount: 800,
        percentage: null,
      });
    }

    const pct = updateComponentAssignmentSchema.safeParse({
      calculation: "percentage",
      amount: 500,
      percentage: 7.5,
    });
    expect(pct.success).toBe(true);
    if (pct.success) {
      expect(pct.data).toEqual({
        calculation: "percentage",
        amount: null,
        percentage: 7.5,
      });
    }

    expect(
      updateComponentAssignmentSchema.safeParse({
        calculation: "percentage",
        amount: null,
        percentage: 100.01,
      }).success,
    ).toBe(false);

    expect(
      updateComponentAssignmentSchema.safeParse({
        calculation: "percentage",
        amount: null,
        percentage: 0,
      }).success,
    ).toBe(false);

    expect(
      addComponentAssignmentSchema.safeParse({
        salaryComponentId: "c1",
        calculation: "flat",
        amount: 0,
        percentage: null,
      }).success,
    ).toBe(false);
  });

  it("validates loan types, loan requests and decisions (LOAN-01, LOAN-10, LOAN-15, LOAN-16)", () => {
    expect(
      loanTypeSchema.safeParse({ name: "Salary advance", description: "", isActive: true }).success,
    ).toBe(true);

    expect(
      loanSchema.safeParse({ loanTypeId: "t1", amount: 1500.5, reason: "Moving costs" }).success,
    ).toBe(true);
    expect(loanSchema.safeParse({ loanTypeId: "t1", amount: 0, reason: "Zero" }).success).toBe(
      false,
    );
    expect(loanSchema.safeParse({ loanTypeId: "t1", amount: null, reason: "None" }).success).toBe(
      false,
    );
    expect(loanSchema.safeParse({ loanTypeId: "t1", amount: 500, reason: "  " }).success).toBe(
      false,
    );

    expect(approveLoanSchema.safeParse({ note: "" }).success).toBe(true);
    expect(rejectLoanSchema.safeParse({ reason: "" }).success).toBe(false);
    expect(rejectLoanSchema.safeParse({ reason: "Over policy limit" }).success).toBe(true);
  });
});
