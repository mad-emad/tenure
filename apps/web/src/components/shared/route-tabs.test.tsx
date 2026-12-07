// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, render, screen, within } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { routes } from "@/lib/routes";
import type { Session } from "@/lib/session/session";
import { SessionProvider } from "@/lib/session/session-provider";
import { RouteTabs } from "./route-tabs";

let pathname = "/";
vi.mock("next/navigation", () => ({ usePathname: () => pathname }));

const admin: Session = {
  user: {
    id: "u1",
    employeeId: "e1",
    displayName: "Mira Holt",
    email: "mira.holt@example.com",
    pictureUrl: null,
  },
  organization: {
    name: "Northwind Studio",
    logoUrl: null,
    timeZone: "UTC",
    currency: "USD",
    isDemo: false,
    demoEndsAt: null,
    demoPerson: null,
  },
  capabilities: {
    isAdmin: true,
    isManager: true,
    hasCompensationPermission: true,
    hasFeedbackRequests: true,
  },
};

function renderTabsAt(path: string, of?: Parameters<typeof RouteTabs>[0]["of"]): void {
  pathname = path;
  render(
    <QueryClientProvider client={new QueryClient()}>
      <SessionProvider session={admin}>
        <RouteTabs of={of} />
      </SessionProvider>
    </QueryClientProvider>,
  );
}

afterEach(cleanup);

describe("RouteTabs (UI-49, UI-62)", () => {
  it("finds the entry holding the current page and marks the deepest matching tab", () => {
    renderTabsAt(`${routes.admin.leavePolicies}/1/edit`);
    const tabs = within(screen.getByRole("navigation", { name: "Sections" }));
    expect(tabs.getAllByRole("link").map((link) => link.textContent)).toEqual([
      "Requests",
      "Policies",
      "Balances",
    ]);
    expect(tabs.getByRole("link", { name: "Policies" }).getAttribute("aria-current")).toBe("page");
    expect(tabs.getByRole("link", { name: "Requests" }).getAttribute("aria-current")).toBeNull();
  });

  it("shows the tabs of the entry it is given", () => {
    renderTabsAt(routes.admin.leave, routes.admin.leave);
    expect(screen.getByRole("link", { name: "Requests" }).getAttribute("aria-current")).toBe(
      "page",
    );
  });

  it("renders nothing on a page whose entry has no tabs", () => {
    renderTabsAt(routes.home);
    expect(screen.queryByRole("navigation")).toBeNull();
  });
});
