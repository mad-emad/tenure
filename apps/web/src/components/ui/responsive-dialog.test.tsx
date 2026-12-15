// @vitest-environment happy-dom
import { act, cleanup, render, renderHook, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { ResponsiveDialog } from "./responsive-dialog";
import { useIsMobile } from "./use-is-mobile";

// A media query list whose `matches` the test flips, telling its listeners as a browser would.
function fakeScreen(phone: boolean) {
  const listeners = new Set<() => void>();
  const list = {
    matches: phone,
    addEventListener: (_: string, listener: () => void) => listeners.add(listener),
    removeEventListener: (_: string, listener: () => void) => listeners.delete(listener),
  };
  vi.stubGlobal(
    "matchMedia",
    vi.fn(() => list),
  );
  return {
    resize(next: boolean) {
      list.matches = next;
      for (const listener of listeners) listener();
    },
  };
}

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

// 10-interface.md UI-16: one breakpoint, `md`, decides phone or not.
describe("useIsMobile", () => {
  it("follows the phone query as the window crosses it", () => {
    const screenSize = fakeScreen(false);
    const { result } = renderHook(() => useIsMobile());
    expect(result.current).toBe(false);
    act(() => screenSize.resize(true));
    expect(result.current).toBe(true);
  });
});

// UI-58: the day of My attendance opens centred on wide screens and as a bottom sheet on phones.
describe("ResponsiveDialog", () => {
  const dialog = (
    <ResponsiveDialog open onOpenChange={() => undefined} title="Monday" footer="Foot">
      Body
    </ResponsiveDialog>
  );

  it("is a centred dialog from md", () => {
    fakeScreen(false);
    render(dialog);
    const content = screen.getByRole("dialog", { name: "Monday" });
    expect(content.dataset["slot"]).toBe("responsive-dialog");
    expect(content.className).toContain("m-auto");
    expect(screen.getByText("Foot")).toBeDefined();
  });

  it("is a bottom sheet on a phone", () => {
    fakeScreen(true);
    render(dialog);
    const content = screen.getByRole("dialog", { name: "Monday" });
    expect(content.className).toContain("slide-in-from-bottom");
    expect(screen.getByText("Body")).toBeDefined();
  });
});
