// @vitest-environment happy-dom
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { CandidateDetailResponse, JobOfferResponse } from "@/lib/api/generated/model";
import { ApiError } from "@/lib/api/problem";
import { TooltipProvider } from "@/components/ui/tooltip";
import { Offer, releaseRefusal } from "./offer";

const release = vi.fn();
const detach = vi.fn();
const refresh = vi.fn(() => Promise.resolve());

vi.mock("@/lib/api/generated/hiring/hiring", () => ({
  useAddJobOfferDocument: () => ({ mutateAsync: vi.fn(), isPending: false }),
  useDeleteJobOfferDocument: () => ({ mutateAsync: detach }),
  useGetJobOfferPay: () => ({ isPending: true }),
  useDeleteJobOffer: () => ({ mutateAsync: vi.fn() }),
  useReleaseJobOffer: () => ({ mutateAsync: release }),
  useCreateJobOffer: () => ({ mutateAsync: vi.fn() }),
  useUpdateJobOffer: () => ({ mutateAsync: vi.fn() }),
  useRecordJobOfferAnswer: () => ({ mutateAsync: vi.fn() }),
  useUpdateJobOfferPay: () => ({ mutateAsync: vi.fn() }),
}));
vi.mock("@/lib/api/generated/organization/organization", () => ({
  useListCompanyOptions: () => ({ data: undefined }),
  useListDepartmentOptions: () => ({ data: undefined }),
}));
vi.mock("@/lib/session/session-provider", () => ({
  useSession: () => ({ organization: { isDemo: true, timeZone: "UTC", currency: "USD" } }),
}));
vi.mock("../hooks/use-invalidate-hiring", () => ({ useInvalidateHiring: () => refresh }));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

const offer: JobOfferResponse = {
  id: "o1",
  candidateId: "c1",
  jobTitle: "Designer",
  company: { id: "co1", name: "Northwind" },
  department: null,
  workType: "permanent",
  timeType: "fullTime",
  joiningDate: "2027-04-01",
  validUntil: "2027-03-20",
  status: "draft",
  isExpired: false,
  releasedAt: null,
  releasedBy: null,
  respondedAt: null,
  responseRecordedBy: null,
  responseNote: "",
  documents: [
    { id: "d1", fileName: "offer.pdf", contentType: "application/pdf", sizeBytes: 9, url: "/f" },
  ],
  can: {
    edit: true,
    release: true,
    recordAnswer: false,
    delete: true,
    viewPay: false,
    editPay: false,
    manageDocuments: true,
  },
};
const candidateWith = (changes: Partial<JobOfferResponse["can"]> = {}) =>
  // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- the offer card reads only these fields
  ({
    id: "c1",
    name: "Sebastián Herrera",
    offer: { ...offer, can: { ...offer.can, ...changes } },
    can: { createOffer: false },
  }) as unknown as CandidateDetailResponse;

const invalidDate = new ApiError(400, {
  status: 400,
  code: "common.validation_failed",
  title: "One or more fields are invalid.",
  errors: { validUntil: ["The validity date must be today or later."] },
});

describe("Offer (HIRE-23, X-43, UI-28)", () => {
  it("explains why a draft cannot be released instead of offering Release", () => {
    render(
      <TooltipProvider>
        <Offer candidate={candidateWith({ release: false })} />
      </TooltipProvider>,
    );
    expect(screen.queryByRole("button", { name: "Release offer" })).toBeNull();
    expect(screen.getByText(/To release this offer, its validity date must be today/)).toBeTruthy();
  });

  it("names the candidate and shows which date stopped a release", async () => {
    release.mockRejectedValueOnce(invalidDate);
    render(
      <TooltipProvider>
        <Offer candidate={candidateWith()} />
      </TooltipProvider>,
    );

    await userEvent.click(screen.getByRole("button", { name: "Release offer" }));
    const dialog = screen.getByRole("dialog", { name: "Release the offer to Sebastián Herrera?" });
    await userEvent.click(within(dialog).getByRole("button", { name: "Release offer" }));

    await vi.waitFor(() =>
      expect(within(dialog).getByText("The validity date must be today or later.")).toBeTruthy(),
    );
    expect(refresh).toHaveBeenCalled();
  });

  it("reloads the candidate when removing a document is refused because it was hired", async () => {
    detach.mockRejectedValueOnce(
      new ApiError(409, { status: 409, code: "common.state_changed", title: "Changed." }),
    );
    render(
      <TooltipProvider>
        <Offer candidate={candidateWith()} />
      </TooltipProvider>,
    );

    await userEvent.click(screen.getByRole("button", { name: "Remove offer.pdf" }));
    const dialog = screen.getByRole("dialog", { name: "Remove offer.pdf?" });
    await userEvent.click(within(dialog).getByRole("button", { name: "Remove file" }));

    await vi.waitFor(() => expect(refresh).toHaveBeenCalledOnce());
  });
});

describe("releaseRefusal", () => {
  it("reads only a validation refusal's field messages", () => {
    expect(releaseRefusal(invalidDate)).toBe("The validity date must be today or later.");
    expect(releaseRefusal(new ApiError(409, { status: 409, code: "common.conflict" }))).toBe(
      undefined,
    );
    expect(releaseRefusal(new Error("offline"))).toBe(undefined);
  });
});
