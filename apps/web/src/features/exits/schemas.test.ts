import { expect, it } from "vitest";
import { exitSchema, decisionSchema } from "./schemas";
it("refuses missing dates and whitespace reasons", () => {
  const input = {
    lastWorkingDate: "2028-02-29",
    reason: " Moving ",
    employeeId: "",
    discussedWithEmployee: null,
  };
  expect(exitSchema.parse(input).reason).toBe("Moving");
  for (const change of [
    { reason: " " },
    { lastWorkingDate: null },
    { lastWorkingDate: "2027-02-29" },
  ])
    expect(exitSchema.safeParse({ ...input, ...change }).success).toBe(false);
});
it("requires a reason only when rejecting", () => {
  expect(decisionSchema(false).safeParse({ note: " " }).success).toBe(false);
  expect(decisionSchema(true).safeParse({ note: "" }).success).toBe(true);
});
