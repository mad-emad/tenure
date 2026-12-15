// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { SidebarToggle, SidebarProvider, useSidebar } from "./sidebar";
import { TooltipProvider } from "./tooltip";

// 10-interface.md UI-51: the sidebar collapses to its rail and remembers it in a cookie.

afterEach(() => {
  cleanup();
  document.cookie = "sidebar=; max-age=0; path=/";
});

function State() {
  const { collapsed } = useSidebar();
  return <output>{collapsed ? "rail" : "open"}</output>;
}

function renderSidebar(defaultCollapsed = false) {
  return render(
    <TooltipProvider>
      <SidebarProvider defaultCollapsed={defaultCollapsed}>
        <SidebarToggle />
        <State />
      </SidebarProvider>
    </TooltipProvider>,
  );
}

describe("sidebar collapse", () => {
  it("collapses to the rail and keeps the choice in a cookie", async () => {
    renderSidebar();
    expect(screen.getByRole("status").textContent).toBe("open");

    await userEvent.click(screen.getByRole("button", { name: "Collapse sidebar" }));

    expect(screen.getByRole("status").textContent).toBe("rail");
    expect(document.cookie).toContain("sidebar=collapsed");
    expect(screen.getByRole("button", { name: "Expand sidebar" })).toBeDefined();
  });

  it("starts as the rail when the cookie said so", () => {
    renderSidebar(true);
    expect(screen.getByRole("status").textContent).toBe("rail");
  });
});
