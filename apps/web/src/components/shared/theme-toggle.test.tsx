// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { ThemeToggle } from "./theme-toggle";

const theme = vi.hoisted(() => ({ resolvedTheme: "light", setTheme: vi.fn() }));
vi.mock("next-themes", () => ({ useTheme: () => theme }));

afterEach(() => {
  cleanup();
  theme.setTheme.mockClear();
});

describe("auth theme control", () => {
  it.each([
    ["light", "dark", "false"],
    ["dark", "light", "true"],
  ] as const)("switches from %s to %s with the keyboard", async (current, next, pressed) => {
    const user = userEvent.setup();
    theme.resolvedTheme = current;
    const { rerender } = render(
      <TooltipProvider>
        <ThemeToggle variant="auth" />
      </TooltipProvider>,
    );
    const toggle = screen.getByRole("button", { name: `Switch to ${next} mode` });
    expect(toggle.getAttribute("aria-pressed")).toBe(pressed);
    expect(toggle.hasAttribute("data-previous-theme")).toBe(false);
    const glyph = toggle.querySelector("svg");
    expect(toggle.querySelectorAll("svg")).toHaveLength(1);
    expect(toggle.querySelector("animate")).toBeNull();
    const from = glyph?.querySelector("path")?.getAttribute("d");
    await user.tab();
    expect(document.activeElement).toBe(toggle);
    await user.keyboard("{Enter}");
    expect(theme.setTheme).toHaveBeenCalledWith(next);
    expect(toggle.getAttribute("data-previous-theme")).toBe(current);
    theme.resolvedTheme = next;
    rerender(
      <TooltipProvider>
        <ThemeToggle variant="auth" />
      </TooltipProvider>,
    );
    expect(toggle.querySelector("svg")).toBe(glyph);
    const to = glyph?.querySelector("path")?.getAttribute("d");
    expect(to).not.toBe(from);
    expect(toggle.querySelector("animate")?.getAttribute("from")).toBe(from);
    expect(toggle.querySelector("animate")?.getAttribute("to")).toBe(to);
  });
});
