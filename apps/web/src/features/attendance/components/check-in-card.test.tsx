// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";
import type { TodayResponse } from "@/lib/api/generated/model";
import type { Session } from "@/lib/session/session";
import { SessionProvider } from "@/lib/session/session-provider";
import { CheckInCard } from "./check-in-card";

const session: Session = {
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
    isAdmin: false,
    isManager: false,
    hasCompensationPermission: false,
    hasFeedbackRequests: false,
  },
};

const before: TodayResponse = {
  workDate: "2026-12-21",
  state: "notCheckedIn",
  nextAction: "checkIn",
  workedMinutes: 0,
  holiday: null,
  punches: [],
};

function renderCard(today: TodayResponse): void {
  render(
    <QueryClientProvider client={new QueryClient()}>
      <SessionProvider session={session}>
        <CheckInCard today={today} />
      </SessionProvider>
    </QueryClientProvider>,
  );
}

afterEach(cleanup);

describe("CheckInCard (ATT-61)", () => {
  // The button is placed by the height of the text beside it, so a line that only came with the
  // first check-in would move the button under the pointer.
  it.each(["notCheckedIn", "weekend", "holiday"] as const)(
    "shows the time worked beside the button before the first check-in (%s)",
    (state) => {
      renderCard({ ...before, state });
      expect(screen.getByRole("button", { name: "Check in" })).toBeDefined();
      expect(screen.getByText("0 min worked today")).toBeDefined();
    },
  );

  it("explains a day with nothing to record instead", () => {
    renderCard({ ...before, state: "onLeave", nextAction: "none" });
    expect(screen.queryByRole("button")).toBeNull();
    expect(screen.queryByText(/worked today/)).toBeNull();
    expect(screen.getByText(/You are on approved leave today/)).toBeDefined();
  });
});
