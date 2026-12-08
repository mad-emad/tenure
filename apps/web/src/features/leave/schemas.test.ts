import { describe, expect, it } from "vitest";
import {
  adjustmentSchema,
  leaveDecisionSchema,
  leaveRequestSchema,
  policySchema,
  toPolicyRequest,
  withinRange,
} from "./schemas";

describe("leave dates", () => {
  const request = {
    leavePolicyId: "9d31e567-3fa2-4a5c-8452-7443aa752558",
    startDate: "2027-03-10",
    endDate: "2027-03-12",
    reason: "",
    portions: [
      { date: "2027-03-09", half: "morning" as const },
      { date: "2027-03-12", half: "afternoon" as const },
    ],
  };
  it("discards stale half-day choices outside the edited range", () => {
    expect(withinRange(leaveRequestSchema.parse(request)).portions).toEqual([request.portions[1]]);
  });
  it("reports an out-of-order date range", () => {
    expect(leaveRequestSchema.safeParse({ ...request, endDate: "2027-03-09" }).success).toBe(false);
  });
});

describe("leave policies", () => {
  const terms = {
    name: "Leave",
    description: "",
    color: "blue",
    type: "unpaid",
    entitlementDays: 24,
    accrualFrequency: "yearly",
    grantTiming: "startOfPeriod",
    resetFrequency: "yearly",
    carryForwardDays: 5,
    waitingPeriodValue: 0,
    waitingPeriodUnit: "days",
    validFrom: "2027-01-01",
    validUntil: "",
    audienceScope: "everyone",
    audienceIds: [],
  };
  it("clears paid-only terms when saving an unpaid policy", () => {
    const data = toPolicyRequest(policySchema.parse(terms));
    expect(data).toMatchObject({
      entitlementDays: null,
      grantTiming: null,
      carryForwardDays: null,
      validUntil: null,
    });
  });
  it("clears the expiry when the date control sends null", () => {
    expect(
      toPolicyRequest(policySchema.parse({ ...terms, validUntil: null })).validUntil,
    ).toBeNull();
  });
  it("asks for a waiting period when the number control is cleared", () => {
    const result = policySchema.safeParse({ ...terms, waitingPeriodValue: null });
    expect(result.error?.issues).toMatchObject([
      { path: ["waitingPeriodValue"], message: "Enter a waiting period (0 to 999)." },
    ]);
  });
  it("asks for a balance when the number control is cleared", () => {
    const result = adjustmentSchema.safeParse({
      balanceDays: null,
      effectiveOn: "2027-01-01",
      reason: "Correction",
    });
    expect(result.error?.issues).toMatchObject([
      { path: ["balanceDays"], message: "Enter a balance in days." },
    ]);
  });
  it("requires selected members for a scoped policy", () => {
    expect(policySchema.safeParse({ ...terms, audienceScope: "department" }).success).toBe(false);
  });
  it("refuses an adjustment with more than two decimals", () => {
    expect(
      adjustmentSchema.safeParse({
        balanceDays: 9.005,
        effectiveOn: "2027-01-01",
        reason: "Correction",
      }).success,
    ).toBe(false);
  });
});

describe("leave decisions", () => {
  it("requires a reason only for decisions that need one", () => {
    expect(leaveDecisionSchema(false).parse({ note: "  " })).toEqual({ note: "" });
    expect(leaveDecisionSchema(true).safeParse({ note: "  " }).error?.issues).toMatchObject([
      { path: ["note"], message: "Enter a reason." },
    ]);
    expect(leaveDecisionSchema(true).parse({ note: "  Dates changed  " }).note).toBe(
      "Dates changed",
    );
    expect(leaveDecisionSchema(false).safeParse({ note: "a".repeat(501) }).success).toBe(false);
  });
});
