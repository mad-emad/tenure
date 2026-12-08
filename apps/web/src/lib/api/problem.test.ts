import { describe, expect, it, vi } from "vitest";
import {
  ApiError,
  applyProblemDetails,
  problemMessage,
  refreshOnStateChanged,
  toFormPath,
} from "./problem";

type Values = { name: string; email: string; items: { amount: number }[] };

function fakeForm() {
  const setError = vi.fn();
  return { form: { setError }, setError };
}

describe("refreshOnStateChanged (X-43)", () => {
  it("invalidates on a concurrent state change", () => {
    const invalidate = vi.fn(async () => undefined);
    refreshOnStateChanged(new ApiError(409, { code: "common.state_changed" }), invalidate);
    expect(invalidate).toHaveBeenCalledOnce();
  });

  it("leaves unrelated errors to the caller", () => {
    const invalidate = vi.fn(async () => undefined);
    refreshOnStateChanged(new ApiError(409, { code: "common.in_use" }), invalidate);
    refreshOnStateChanged(new ApiError(403, { code: "common.forbidden" }), invalidate);
    expect(invalidate).not.toHaveBeenCalled();
  });
});

describe("toFormPath", () => {
  it("turns JSON paths into form paths", () => {
    expect(toFormPath("items[0].amount")).toBe("items.0.amount");
    expect(toFormPath("$.name")).toBe("name");
    expect(toFormPath("name")).toBe("name");
  });
});

describe("applyProblemDetails (05-architecture.md WEB-26)", () => {
  it("puts field errors on their fields and focuses the first", () => {
    const { form, setError } = fakeForm();
    const error = new ApiError(400, {
      code: "common.validation_failed",
      errors: {
        name: ["Name is required."],
        "items[0].amount": ["Must be positive.", "Too many decimals."],
      },
    });
    applyProblemDetails<Values>(form, error);
    expect(setError).toHaveBeenCalledWith(
      "name",
      { type: "server", message: "Name is required." },
      { shouldFocus: true },
    );
    expect(setError).toHaveBeenCalledWith(
      "items.0.amount",
      { type: "server", message: "Must be positive. Too many decimals." },
      { shouldFocus: false },
    );
  });

  it("puts an invalid reference on its field", () => {
    const { form, setError } = fakeForm();
    applyProblemDetails<Values>(
      form,
      new ApiError(400, { code: "common.invalid_reference", errors: { email: ["Unknown."] } }),
    );
    expect(setError).toHaveBeenCalledWith(
      "email",
      { type: "server", message: "Unknown." },
      { shouldFocus: true },
    );
  });

  it("puts a conflict on the field it names", () => {
    const { form, setError } = fakeForm();
    applyProblemDetails<Values>(
      form,
      new ApiError(409, {
        code: "common.conflict",
        title: "This name is already used.",
        field: "name",
      }),
    );
    expect(setError).toHaveBeenCalledWith(
      "name",
      { type: "server", message: "This name is already used." },
      { shouldFocus: true },
    );
  });

  it("puts a module code on the field it names (ATT-51)", () => {
    const { form, setError } = fakeForm();
    applyProblemDetails<Values>(
      form,
      new ApiError(422, {
        code: "attendance.punch_in_future",
        title: "This time is in the future.",
        field: "name",
      }),
    );
    expect(setError).toHaveBeenCalledWith(
      "name",
      { type: "server", message: "This time is in the future." },
      { shouldFocus: true },
    );
  });

  it("puts a mapped module code on its field", () => {
    const { form, setError } = fakeForm();
    applyProblemDetails<Values>(
      form,
      new ApiError(403, { code: "setup.invalid_code", title: "Wrong code." }),
      {
        "setup.invalid_code": "name",
      },
    );
    expect(setError).toHaveBeenCalledWith(
      "name",
      { type: "server", message: "Wrong code." },
      { shouldFocus: true },
    );
  });

  it("makes anything else the form's own error", () => {
    const { form, setError } = fakeForm();
    applyProblemDetails<Values>(
      form,
      new ApiError(401, {
        code: "identity.invalid_credentials",
        detail: "The email or password is incorrect.",
      }),
    );
    expect(setError).toHaveBeenCalledWith("root.server", {
      type: "server",
      message: "The email or password is incorrect.",
    });
  });

  it("treats a validation failure without field errors as the form's error", () => {
    const { form, setError } = fakeForm();
    applyProblemDetails<Values>(
      form,
      new ApiError(400, { code: "common.validation_failed", title: "Invalid." }),
    );
    expect(setError).toHaveBeenCalledWith("root.server", { type: "server", message: "Invalid." });
  });

  it("throws an error that is not an ApiError again", () => {
    const { form } = fakeForm();
    const failure = new TypeError("Failed to fetch");
    expect(() => applyProblemDetails<Values>(form, failure)).toThrow(failure);
  });
});

describe("problemMessage", () => {
  it("builds the in-use sentence (X-32)", () => {
    const error = new ApiError(409, {
      code: "common.in_use",
      references: [
        { entityType: "Employee", count: 3 },
        { entityType: "LeavePolicy", count: 1 },
        { entityType: "Company", count: 2 },
      ],
    });
    expect(problemMessage(error, "department")).toBe(
      "This department is used by 3 people, 1 leave policy and 2 companies.",
    );
  });

  it("adds -ies only after a consonant and y (X-32)", () => {
    const error = new ApiError(409, {
      code: "common.in_use",
      references: [
        { entityType: "Holiday", count: 2 },
        { entityType: "Survey", count: 1 },
        { entityType: "ExpenseCategory", count: 4 },
        { entityType: "PublicHoliday", count: 3 },
      ],
    });
    expect(problemMessage(error, "calendar")).toBe(
      "This calendar is used by 2 holidays, 1 survey, 4 expense categories and 3 public holidays.",
    );
  });

  it("uses the detail, then the title", () => {
    expect(problemMessage(new ApiError(400, { title: "Bad.", detail: "Too long." }))).toBe(
      "Too long.",
    );
    expect(problemMessage(new ApiError(400, { title: "Bad." }))).toBe("Bad.");
  });

  it("never shows an exception message", () => {
    expect(problemMessage(new Error("NullReferenceException at line 3"))).toBe(
      "Something went wrong. Try again.",
    );
  });
});
