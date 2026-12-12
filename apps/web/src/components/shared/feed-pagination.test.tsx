// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { FeedPagination, lastPageOf } from "./feed-pagination";

afterEach(cleanup);

function renderAt(page: number, total: number) {
  const onPageChange = vi.fn<(page: number) => void>();
  render(<FeedPagination page={page} pageSize={10} total={total} onPageChange={onPageChange} />);
  return onPageChange;
}

describe("lastPageOf", () => {
  it("counts whole pages and gives an empty feed one page", () => {
    expect(lastPageOf(0, 10)).toBe(1);
    expect(lastPageOf(10, 10)).toBe(1);
    expect(lastPageOf(11, 10)).toBe(2);
  });
});

describe("FeedPagination (UI-44)", () => {
  it("stays on a page that has items", () => {
    const onPageChange = renderAt(3, 25);
    expect(onPageChange).not.toHaveBeenCalled();
    expect(screen.getByText("Page 3 of 3 (25 total)")).toBeTruthy();
  });

  it("moves back to the last page when the current one emptied", () => {
    expect(renderAt(3, 20)).toHaveBeenCalledWith(2);
  });

  it("moves back to page 1 when the whole feed emptied, so its empty state shows", () => {
    expect(renderAt(2, 0)).toHaveBeenCalledWith(1);
  });
});
