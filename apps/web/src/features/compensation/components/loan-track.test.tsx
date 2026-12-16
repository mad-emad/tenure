// @vitest-environment happy-dom
import { cleanup, render, screen, within } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { LoanTrack } from "./loan-track";

vi.mock("@/lib/session/session-provider", () => ({
  useSession: () => ({ organization: { isDemo: false, timeZone: "UTC", currency: "USD" } }),
}));

afterEach(cleanup);

const loan = {
  submittedAt: "2026-03-02T09:00:00Z",
  decidedAt: null,
  paidOutOn: null,
  completedOn: null,
};

function steps() {
  return within(screen.getByRole("list", { name: "Progress" })).getAllByRole("listitem");
}

// LOAN-15 to LOAN-18: waiting, approved, paid out, completed; a rejection is final.
describe("LoanTrack", () => {
  it("marks the step a waiting loan waits for", () => {
    render(<LoanTrack loan={{ ...loan, status: "waiting" }} />);
    expect(steps()).toHaveLength(4);
    const current = steps().filter((step) => step.getAttribute("aria-current") === "step");
    expect(current.map((step) => step.textContent)).toEqual(["Approved"]);
  });

  it("waits for nothing once the loan is completed", () => {
    render(
      <LoanTrack
        loan={{
          ...loan,
          status: "completed",
          decidedAt: "2026-03-03T09:00:00Z",
          paidOutOn: "2026-03-05",
          completedOn: "2026-09-05",
        }}
      />,
    );
    expect(steps().some((step) => step.hasAttribute("aria-current"))).toBe(false);
  });

  it("stops a rejected loan at the rejection", () => {
    render(<LoanTrack loan={{ ...loan, status: "rejected", decidedAt: "2026-03-03T09:00:00Z" }} />);
    expect(steps()).toHaveLength(2);
    expect(steps()[1]?.textContent).toContain("Rejected");
    expect(screen.queryByText("Paid out")).toBeNull();
  });
});
