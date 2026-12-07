import { describe, expect, it } from "vitest";
import { ApiError } from "@/lib/api/problem";
import { importProblems } from "./import-file";

describe("importProblems", () => {
  it("PPL-51 lists each row error of a refused commit", () => {
    const error = new ApiError(400, {
      title: "Some rows have errors.",
      errors: {
        "row 4: Work email": ["This email is already in use"],
        "row 6: Shift": ["Unknown"],
      },
    });
    expect(importProblems(error)).toEqual([
      "row 4: Work email: This email is already in use",
      "row 6: Shift: Unknown",
    ]);
  });

  it("falls back to the problem's message", () => {
    expect(importProblems(new ApiError(409, { title: "Try again." }))).toHaveLength(1);
  });
});
