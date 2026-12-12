import { describe, expect, it, vi } from "vitest";
import { ApiError } from "@/lib/api/problem";
import { applyExitProblem, resignationBlocked } from "./problems";

const conflict = new ApiError(409, {
  status: 409,
  code: "common.conflict",
  title: "This value is already used.",
});

describe("applyExitProblem (EXIT-04, EXIT-30)", () => {
  it("shows a resignation's conflict as the form's own neutral error", () => {
    const form = { setError: vi.fn() };
    applyExitProblem(form, conflict, true);
    expect(form.setError).toHaveBeenCalledExactlyOnceWith("root.server", {
      type: "server",
      message: resignationBlocked,
    });
  });

  it("leaves a termination's conflict on the field it names", () => {
    const form = { setError: vi.fn() };
    const taken = new ApiError(409, {
      status: 409,
      code: "common.conflict",
      title: "This value is already used.",
      field: "employeeId",
    });
    applyExitProblem(form, taken, false);
    expect(form.setError).toHaveBeenCalledExactlyOnceWith(
      "employeeId",
      { type: "server", message: "This value is already used." },
      { shouldFocus: true },
    );
  });
});
