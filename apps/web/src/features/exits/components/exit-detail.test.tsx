// @vitest-environment happy-dom
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { ExitDetailResponse } from "@/lib/api/generated/model";
import { ApiError } from "@/lib/api/problem";
import { TooltipProvider } from "@/components/ui/tooltip";
import { ExitDetail } from "./exit-detail";

const withdraw = vi.fn();
const detach = vi.fn();
const refresh = vi.fn(() => Promise.resolve());

vi.mock("@/lib/api/generated/exits/exits", () => ({
  useApproveExit: () => ({ mutateAsync: vi.fn() }),
  useRejectExit: () => ({ mutateAsync: vi.fn() }),
  useWithdrawExit: () => ({ mutateAsync: withdraw }),
  useAddExitAttachment: () => ({ mutateAsync: vi.fn(), isPending: false }),
  useDeleteExitAttachment: () => ({ mutateAsync: detach }),
  useFileResignation: () => ({ mutateAsync: vi.fn() }),
  useFileTermination: () => ({ mutateAsync: vi.fn() }),
  useUpdateExit: () => ({ mutateAsync: vi.fn() }),
}));
vi.mock("@/lib/api/generated/people/people", () => ({
  useListDirectory: () => ({ data: undefined, isFetching: false }),
}));
vi.mock("@/lib/session/session-provider", () => ({
  useSession: () => ({
    organization: { isDemo: true, timeZone: "UTC", currency: "USD" },
    user: { employeeId: "admin" },
  }),
}));
vi.mock("next/navigation", () => ({ useRouter: () => ({ replace: vi.fn() }) }));
vi.mock("../hooks/use-invalidate-exits", () => ({ useInvalidateExits: () => refresh }));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

const decided = new ApiError(409, {
  status: 409,
  code: "common.state_changed",
  title: "This request has changed. Reload to see its current state.",
});

const record: ExitDetailResponse = {
  id: "x1",
  employee: {
    id: "e1",
    name: "Bogdan Ilie",
    employeeNumber: "E-0047",
    jobTitle: "Analyst",
    companyName: "Northwind",
    departmentName: null,
    endDate: null,
  },
  filedBy: { id: "e1", name: "Bogdan Ilie" },
  kind: "resignation",
  lastWorkingDate: "2027-03-31",
  reason: "Moving abroad.",
  discussedWithEmployee: false,
  status: "waiting",
  tab: "waiting",
  decidedBy: null,
  decidedAt: null,
  approvedAutomatically: false,
  decisionNote: "",
  employmentEndsOn: null,
  lastDayPassed: false,
  targetIsDemoProtected: false,
  attachments: [
    { id: "a1", fileName: "letter.pdf", contentType: "application/pdf", sizeBytes: 9, url: "/f" },
  ],
  openItems: null,
  can: { edit: false, withdraw: true, approve: false, reject: false, manageAttachments: true },
  createdAt: "2027-03-01T09:00:00Z",
  updatedAt: "2027-03-01T09:00:00Z",
};

describe("ExitDetail (X-43, UI-28)", () => {
  it("names the person when withdrawing and reloads a request decided meanwhile", async () => {
    withdraw.mockRejectedValueOnce(decided);
    render(
      <TooltipProvider>
        <ExitDetail record={record} />
      </TooltipProvider>,
    );

    await userEvent.click(screen.getByRole("button", { name: "Withdraw" }));
    const dialog = screen.getByRole("dialog", { name: "Withdraw the resignation of Bogdan Ilie?" });
    await userEvent.click(within(dialog).getByRole("button", { name: "Withdraw request" }));

    await vi.waitFor(() => expect(refresh).toHaveBeenCalledWith("x1", "e1"));
    expect(within(dialog).getByText(decided.title ?? "")).toBeTruthy();
  });

  it("reloads the request when removing a file is refused because it was decided", async () => {
    detach.mockRejectedValueOnce(decided);
    render(
      <TooltipProvider>
        <ExitDetail record={record} />
      </TooltipProvider>,
    );

    await userEvent.click(screen.getByRole("button", { name: "Remove letter.pdf" }));
    const dialog = screen.getByRole("dialog", { name: "Remove letter.pdf?" });
    await userEvent.click(within(dialog).getByRole("button", { name: "Remove file" }));

    await vi.waitFor(() => expect(refresh).toHaveBeenCalledWith("x1", "e1"));
    expect(detach).toHaveBeenCalledWith({ id: "x1", attachmentId: "a1" });
  });
});
