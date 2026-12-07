import { describe, expect, it } from "vitest";
import { filterValue } from "./people-filters";

describe("filterValue (PPL-60, PPL-61)", () => {
  it.each([
    [{ companyId: "c1" }, "c1"],
    [{ companyId: "" }, null],
    [{ companyId: ["c1", "c2"] }, null],
    [{}, null],
  ])("reads %j as %s", (filters, expected) => {
    expect(filterValue({ filters }, "companyId")).toBe(expected);
  });
});
