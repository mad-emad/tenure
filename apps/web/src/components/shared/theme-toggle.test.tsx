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
    render(
      <TooltipProvider>
        <ThemeToggle variant="auth" />
      </TooltipProvider>,
    );
    const toggle = screen.getByRole("button", { name: `Switch to ${next} mode` });
    expect(toggle.getAttribute("aria-pressed")).toBe(pressed);
    expect(toggle.hasAttribute("data-previous-theme")).toBe(false);
    await user.tab();
    expect(document.activeElement).toBe(toggle);
    await user.keyboard("{Enter}");
    expect(theme.setTheme).toHaveBeenCalledWith(next);
    expect(toggle.getAttribute("data-previous-theme")).toBe(current);
  });
});
