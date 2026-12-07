// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";
import type { PayslipPreviewResponse } from "@/lib/api/generated/model";
import { SessionProvider } from "@/lib/session/session-provider";
import { PayslipPreviewCard } from "./payslip-preview-card";

afterEach(cleanup);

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

function renderPreview(preview: PayslipPreviewResponse) {
  return render(
    <QueryClientProvider client={new QueryClient()}>
      <SessionProvider session={session}>
        <PayslipPreviewCard preview={preview} />
      </SessionProvider>
    </QueryClientProvider>,
  );
}

const baseEmployee = {
  id: "e1",
  name: "Lina Haddad",
  employeeNumber: "EMP-014",
  jobTitle: "Product Designer",
  companyName: "Northstar Europe",
  departmentName: "Design",
  joiningDate: "2025-02-01",
  endDate: null,
};

describe("PayslipPreviewCard (COMP-30 to COMP-36)", () => {
  it("renders banner, percentage line, totals, benefits, partial-month note and negative-net warning", () => {
    renderPreview({
      month: "2026-12-01",
      organizationName: "Northstar Labs",
      employee: baseEmployee,
      employmentEndedOn: null,
      figures: {
        paymentMethod: "bankTransfer",
        basicSalary: 4000,
        earnings: [
          { name: "Basic salary", percentage: null, amount: 4000 },
          { name: "Housing allowance", percentage: null, amount: 800 },
          { name: "Transport allowance", percentage: 10, amount: 400 },
        ],
        deductions: [{ name: "Pension", percentage: 5, amount: 5500 }],
        benefits: [{ name: "Health insurance", percentage: null, amount: 150 }],
        grossPay: 5200,
        totalDeductions: 5500,
        netPay: -300,
        totalBenefits: 150,
        deductionsExceedGross: true,
        partialMonth: true,
      },
    });

    expect(screen.getByText("Northstar Labs")).toBeTruthy();
    expect(screen.getByText("Northstar Europe")).toBeTruthy();
    expect(screen.getByText("December 2026")).toBeTruthy();
    expect(
      screen.getByText(
        "Preview computed from the current pay structure. This is not a payslip of record.",
      ),
    ).toBeTruthy();
    expect(screen.getAllByText("Basic salary")).toHaveLength(1);
    expect(screen.getByText("Transport allowance (10%)")).toBeTruthy();
    expect(screen.getByText("No proration is applied.")).toBeTruthy();
    expect(screen.getByText("Deductions exceed gross pay.")).toBeTruthy();
    expect(screen.getByText("-$300.00")).toBeTruthy();
    expect(screen.getByText("Health insurance")).toBeTruthy();
  });

  it("shows ended employment message when no preview is available (COMP-35)", () => {
    renderPreview({
      month: "2026-12-01",
      organizationName: "Northstar Labs",
      employee: { ...baseEmployee, endDate: "2026-11-15" },
      employmentEndedOn: "2026-11-15",
      figures: null,
    });

    expect(screen.getByText("No preview: employment ended on Nov 15, 2026.")).toBeTruthy();
  });
});
