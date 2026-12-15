// @vitest-environment happy-dom
import { renderHook } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { useArrived } from "./section-card";

// 10-interface.md UI-42: data that replaces a placeholder fades in; cached data shows at once.
describe("useArrived", () => {
  it("is true once data that was loading at mount arrives", () => {
    const { result, rerender } = renderHook(({ pending }) => useArrived(pending), {
      initialProps: { pending: true },
    });
    expect(result.current).toBe(false);
    rerender({ pending: false });
    expect(result.current).toBe(true);
  });

  it("stays false for data already there at mount", () => {
    const { result } = renderHook(() => useArrived(false));
    expect(result.current).toBe(false);
  });
});
