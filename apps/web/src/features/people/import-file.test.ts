import { describe, expect, it } from "vitest";
import { ApiError } from "@/lib/api/problem";
import { importProblems, workbookProblem } from "./import-file";

describe("workbookProblem", () => {
  it("PPL-50 accepts an .xlsx workbook up to 2 MB", () => {
    expect(workbookProblem({ name: "People.XLSX", size: 2 * 1024 * 1024 })).toBeNull();
  });

  it("PPL-50 refuses another format and a larger file", () => {
    expect(workbookProblem({ name: "people.csv", size: 10 })).toBe(
      "people.csv is not an Excel workbook (.xlsx).",
    );
    expect(workbookProblem({ name: "people.xlsx", size: 2 * 1024 * 1024 + 1 })).toBe(
      "people.xlsx is larger than 2 MB.",
    );
  });
});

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
