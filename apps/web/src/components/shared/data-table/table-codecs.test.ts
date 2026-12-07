import { describe, expect, it } from "vitest";
import {
  clampPage,
  formatSort,
  isActiveFilter,
  nextSort,
  pageNumbers,
  parseSort,
  rangeText,
  toParams,
} from "./table-codecs";

describe("sort codec (API-58)", () => {
  it("reads a leading minus as descending", () => {
    expect(parseSort("-hireDate")).toEqual({ key: "hireDate", descending: true });
    expect(parseSort("name")).toEqual({ key: "name", descending: false });
  });

  it("writes the same form back", () => {
    expect(formatSort({ key: "hireDate", descending: true })).toBe("-hireDate");
    expect(formatSort({ key: "name", descending: false })).toBe("name");
  });

  it("sorts a new column ascending and flips the sorted one", () => {
    expect(nextSort("name", "hireDate")).toBe("hireDate");
    expect(nextSort("name", "name")).toBe("-name");
    expect(nextSort("-name", "name")).toBe("name");
  });
});

describe("isActiveFilter", () => {
  it("treats empty values and the default as inactive", () => {
    expect(isActiveFilter(null)).toBe(false);
    expect(isActiveFilter([])).toBe(false);
    expect(isActiveFilter("active", "active")).toBe(false);
    expect(isActiveFilter(["a", "b"], ["a", "b"])).toBe(false);
  });

  it("treats anything else as active", () => {
    expect(isActiveFilter("archived", "active")).toBe(true);
    expect(isActiveFilter(["a"])).toBe(true);
  });
});

describe("toParams (WEB-28)", () => {
  it("always sends paging and sort, and leaves empty search and filters out", () => {
    expect(
      toParams({
        page: 2,
        pageSize: 25,
        sort: "-name",
        q: "  ",
        filters: { status: null, departmentId: [] },
      }),
    ).toEqual({ page: 2, pageSize: 25, sort: "-name" });
  });

  it("trims the search and repeats multi-value filters", () => {
    expect(
      toParams({
        page: 1,
        pageSize: 10,
        sort: "name",
        q: " ana ",
        filters: { status: "active", departmentId: ["d1", "d2"] },
      }),
    ).toEqual({
      page: 1,
      pageSize: 10,
      sort: "name",
      q: "ana",
      status: "active",
      departmentId: ["d1", "d2"],
    });
  });
});

describe("rangeText (UI-40)", () => {
  it("shows the rows of the page and the total", () => {
    expect(rangeText(2, 25, 153)).toBe("Showing 26–50 of 153");
    expect(rangeText(7, 25, 153)).toBe("Showing 151–153 of 153");
    expect(rangeText(1, 25, 0)).toBe("Showing 0 of 0");
  });

  it("shows no rows for a page past the end, with the real total", () => {
    expect(rangeText(99, 25, 10)).toBe("Showing 0 of 10");
    expect(rangeText(2, 25, 25)).toBe("Showing 0 of 25");
  });
});

describe("clampPage (X-20)", () => {
  it("makes a page below 1 page 1", () => {
    expect(clampPage(0)).toBe(1);
    expect(clampPage(-3)).toBe(1);
    expect(clampPage(4)).toBe(4);
  });
});

describe("pageNumbers", () => {
  it("lists every page when there are few", () => {
    expect(pageNumbers(1, 3)).toEqual([1, 2, 3]);
  });

  it("keeps the ends and the neighbours of the current page, with gaps", () => {
    expect(pageNumbers(5, 10)).toEqual([1, "gap", 4, 5, 6, "gap", 10]);
    expect(pageNumbers(1, 10)).toEqual([1, 2, "gap", 10]);
    expect(pageNumbers(10, 10)).toEqual([1, "gap", 9, 10]);
  });
});
