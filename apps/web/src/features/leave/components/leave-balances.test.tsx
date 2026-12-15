// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, fireEvent, render, screen, within } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import {
  LeaveLedgerKind,
  LeavePolicyType,
  NullableOfAccrualFrequency as AccrualFrequency,
  NullableOfGrantTiming as GrantTiming,
  NullableOfResetFrequency as ResetFrequency,
  TagColor,
  type LeavePolicyBalance,
} from "@/lib/api/generated/model";
import { SessionProvider } from "@/lib/session/session-provider";
import { LeaveBalances } from "./leave-balances";

const session = {
  user: {
    id: "u1",
    employeeId: "e1",
    displayName: "Amara Okafor",
    email: "amara@northstarlabs.example",
    pictureUrl: null,
  },
  organization: {
    name: "Northstar Labs",
    logoUrl: null,
    timeZone: "UTC",
    currency: "USD",
    isDemo: true,
    demoEndsAt: null,
    demoPerson: null,
  },
  capabilities: {
    isAdmin: true,
    isManager: false,
    hasCompensationPermission: true,
    hasFeedbackRequests: false,
  },
};

const paidPolicy: LeavePolicyBalance = {
  policy: {
    id: "11111111-1111-1111-1111-111111111111",
    name: "Annual leave",
    description: "",
    color: TagColor.blue,
    type: LeavePolicyType.paid,
    entitlementDays: 20,
    accrualFrequency: AccrualFrequency.yearly,
    grantTiming: GrantTiming.startOfPeriod,
    resetFrequency: ResetFrequency.yearly,
    carryForwardDays: 5,
    validFrom: "2020-01-01",
    validUntil: null,
  },
  figures: {
    year: 2027,
    carriedForward: 5,
    granted: 20,
    adjusted: 0,
    taken: 3,
    balance: 22,
    booked: 2,
    waiting: 2,
    availableNow: 18,
    nextYearBooked: 0,
    nextYearWaiting: 0,
  },
  history: [
    {
      date: "2027-01-01",
      kind: LeaveLedgerKind.grant,
      amount: 20,
      balance: 25,
      requestId: null,
      note: "",
    },
  ],
};

const unpaidPolicy: LeavePolicyBalance = {
  policy: {
    id: "22222222-2222-2222-2222-222222222222",
    name: "Unpaid leave",
    description: "",
    color: TagColor.violet,
    type: LeavePolicyType.unpaid,
    entitlementDays: null,
    accrualFrequency: null,
    grantTiming: null,
    resetFrequency: null,
    carryForwardDays: null,
    validFrom: "2020-01-01",
    validUntil: null,
  },
  figures: null,
  history: [],
};

afterEach(cleanup);

describe("LeaveBalances", () => {
  it("shows what is left of a paid policy only, with a named adjust button", () => {
    const onAdjust = vi.fn();
    render(
      <QueryClientProvider client={new QueryClient()}>
        <SessionProvider session={session}>
          <LeaveBalances policies={[paidPolicy, unpaidPolicy]} onAdjust={onAdjust} />
        </SessionProvider>
      </QueryClientProvider>,
    );
    expect(screen.getByText("18").parentElement?.textContent).toBe("18 days available");
    expect(screen.queryByText("Unpaid leave")).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "Adjust balance for Annual leave" }));
    expect(onAdjust).toHaveBeenCalledWith(paidPolicy);
  });

  it("keeps the whole sum, the entitlement and the history behind Details", () => {
    render(
      <QueryClientProvider client={new QueryClient()}>
        <SessionProvider session={session}>
          <LeaveBalances policies={[paidPolicy]} />
        </SessionProvider>
      </QueryClientProvider>,
    );
    expect(screen.queryByText("Carried forward")).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "Details of Annual leave" }));

    const dialog = screen.getByRole("dialog", { name: "Annual leave" });
    expect(dialog.textContent).toContain("Resets each January (up to 5 days carry forward).");
    expect(within(dialog).getByText("Carried forward").nextElementSibling?.textContent).toBe(
      "5 days",
    );
    // A part that is zero and only explains itself is left out.
    expect(within(dialog).queryByText("Adjusted")).toBeNull();
    expect(within(dialog).getByText("Grant")).toBeTruthy();
  });

  it("renders an empty state when no policies apply", () => {
    render(<LeaveBalances policies={[]} />);
    expect(screen.getByText(/No leave policies apply/i)).toBeTruthy();
  });
});
