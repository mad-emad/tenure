// @vitest-environment happy-dom
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { CandidateDetailResponse } from "@/lib/api/generated/model";
import { ApiError } from "@/lib/api/problem";
import { CandidatePage } from "./candidate-page";

const remove = vi.fn();
const refresh = vi.fn(() => Promise.resolve());
const replace = vi.fn();

// oxlint-disable-next-line typescript/no-unsafe-type-assertion -- the page reads only these fields
const candidate = {
  id: "c1",
  name: "Sebastián Herrera",
  jobTitle: "Designer",
  stage: "notStarted",
  email: "sebastian@example.com",
  phone: "",
  department: null,
  hiredEmployee: null,
  tasks: [],
  offer: null,
  can: { hire: false, edit: false, delete: true, createOffer: false, createTask: false },
} as unknown as CandidateDetailResponse;

vi.mock("@/lib/api/generated/hiring/hiring", () => ({
  useGetCandidate: () => ({ isPending: false, isError: false, data: candidate }),
  useDeleteCandidate: () => ({ mutateAsync: remove }),
  getListCandidatesQueryKey: () => ["candidates"],
  getListMyFeedbackRequestsQueryKey: () => ["feedback"],
  useCreateCandidate: () => ({ mutateAsync: vi.fn() }),
  useUpdateCandidate: () => ({ mutateAsync: vi.fn() }),
  useCreateCandidateTask: () => ({ mutateAsync: vi.fn() }),
  useUpdateCandidateTask: () => ({ mutateAsync: vi.fn() }),
  useDeleteCandidateTask: () => ({ mutateAsync: vi.fn() }),
  useRecordCandidateTaskFeedback: () => ({ mutateAsync: vi.fn() }),
  useAddJobOfferDocument: () => ({ mutateAsync: vi.fn(), isPending: false }),
  useDeleteJobOfferDocument: () => ({ mutateAsync: vi.fn() }),
  useGetJobOfferPay: () => ({ isPending: true }),
  useDeleteJobOffer: () => ({ mutateAsync: vi.fn() }),
  useReleaseJobOffer: () => ({ mutateAsync: vi.fn() }),
  useCreateJobOffer: () => ({ mutateAsync: vi.fn() }),
  useUpdateJobOffer: () => ({ mutateAsync: vi.fn() }),
  useRecordJobOfferAnswer: () => ({ mutateAsync: vi.fn() }),
  useUpdateJobOfferPay: () => ({ mutateAsync: vi.fn() }),
}));
vi.mock("@/lib/api/generated/organization/organization", () => ({
  useListCompanyOptions: () => ({ data: undefined }),
  useListDepartmentOptions: () => ({ data: undefined }),
}));
vi.mock("@/lib/api/generated/people/people", () => ({
  useListDirectory: () => ({ data: undefined, isFetching: false }),
}));
vi.mock("@/lib/session/session-provider", () => ({
  useSession: () => ({ organization: { isDemo: false, timeZone: "UTC", currency: "USD" } }),
}));
vi.mock("next/navigation", () => ({ useRouter: () => ({ replace, push: vi.fn() }) }));
vi.mock("../hooks/use-invalidate-hiring", () => ({ useInvalidateHiring: () => refresh }));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

describe("CandidatePage delete (HIRE-05, X-43)", () => {
  it("reloads the candidate and stays on the page when the candidate was hired meanwhile", async () => {
    remove.mockRejectedValueOnce(
      new ApiError(409, { status: 409, code: "common.state_changed", title: "Hired meanwhile." }),
    );
    render(
      <QueryClientProvider client={new QueryClient()}>
        <CandidatePage id="c1" hireForm={() => null} />
      </QueryClientProvider>,
    );

    await userEvent.click(screen.getByRole("button", { name: "Delete" }));
    const dialog = screen.getByRole("dialog", { name: "Delete Sebastián Herrera?" });
    await userEvent.click(within(dialog).getByRole("button", { name: "Delete candidate" }));

    await vi.waitFor(() => expect(refresh).toHaveBeenCalledOnce());
    expect(within(dialog).getByText("Hired meanwhile.")).toBeTruthy();
    expect(replace).not.toHaveBeenCalled();
  });
});
