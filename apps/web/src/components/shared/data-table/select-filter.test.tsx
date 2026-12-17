// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { DateRangeFilter, SearchFilter } from "./select-filter";

afterEach(cleanup);

function renderRange(from: string | null, to: string | null) {
  render(
    <TooltipProvider>
      <DateRangeFilter label="Submitted" from={from} to={to} onChange={() => undefined} />
    </TooltipProvider>,
  );
  return screen.getByRole("button", { name: /Submitted/ });
}

// One field for both ends of a span of dates (UI-39): the lists refuse a first day after the last.
describe("DateRangeFilter", () => {
  it("reads an unset span as empty, whether a list hands it over as null or as an empty string", () => {
    expect(renderRange(null, null).textContent).toContain("Submitted");
    cleanup();
    expect(renderRange("", "").textContent).toContain("Submitted");
  });

  it("shows a set span, and one end alone as a span of that day", () => {
    expect(renderRange("2026-03-02", "2026-03-06").textContent).toMatch(/Mar 2.*6, 2026/);
    cleanup();
    expect(renderRange("2026-03-02", "").textContent).toContain("Mar 2, 2026");
  });
});

describe("SearchFilter", () => {
  it("names itself in the field and to assistive technology, with no label above", () => {
    render(<SearchFilter label="Search praise" value="" onChange={() => undefined} />);
    const field = screen.getByRole("searchbox", { name: "Search praise" });
    expect(field.getAttribute("placeholder")).toBe("Search praise");
    expect(document.querySelector("label")).toBeNull();
  });
});
