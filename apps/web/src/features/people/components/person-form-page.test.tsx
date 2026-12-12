// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { CandidateDetailResponse } from "@/lib/api/generated/model";
import { ApiError } from "@/lib/api/problem";
import { PersonFormPage } from "./person-form-page";

const hire = vi.fn();
const problem = vi.fn();

vi.mock("@/lib/api/generated/hiring/hiring", () => ({
  useHireCandidate: () => ({ mutateAsync: hire }),
  getListCandidatesQueryKey: () => ["/api/v1/candidates"],
  getGetCandidateQueryKey: (id: string) => [`/api/v1/candidates/${id}`],
}));
vi.mock("@/lib/api/generated/people/people", () => ({
  useCreateEmployee: () => ({ mutateAsync: vi.fn() }),
  useListDirectory: () => ({ data: undefined, isFetching: false }),
}));
vi.mock("@/lib/api/generated/attendance/attendance", () => ({
  useListShiftOptions: () => ({ data: undefined }),
}));
vi.mock("@/lib/api/generated/organization/organization", () => ({
  useListCompanyOptions: () => ({ data: undefined }),
  useListDepartmentOptions: () => ({ data: undefined }),
}));
vi.mock("@/lib/session/session-provider", () => ({
  useSession: () => ({ organization: { isDemo: false, timeZone: "UTC", currency: "USD" } }),
}));
vi.mock("next/navigation", () => ({ useRouter: () => ({ push: vi.fn() }) }));
vi.mock("../hooks/use-invalidate-people", () => ({ useInvalidatePeople: () => vi.fn() }));
vi.mock("@/components/shared/notify", () => ({
  notify: {
    success: vi.fn(),
    problem: (error: unknown) => {
      problem(error);
    },
  },
}));
// The form's own rules have their tests in schemas.test.ts; here every value passes them.
vi.mock("@hookform/resolvers/zod", () => ({
  zodResolver: () => (values: unknown) => ({ values, errors: {} }),
}));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

// oxlint-disable-next-line typescript/no-unsafe-type-assertion -- the form reads only these fields
const candidate = {
  id: "c1",
  name: "Sebastián Herrera",
  email: "sebastian@example.com",
  phone: "",
  offer: {
    jobTitle: "Designer",
    company: { id: "co1", name: "Northwind" },
    department: null,
    joiningDate: "2027-04-01",
    workType: "permanent",
    timeType: "fullTime",
  },
} as unknown as CandidateDetailResponse;

describe("PersonFormPage hire (HIRE-44, X-43)", () => {
  it("reloads the candidate and tells why when another Admin hired first", async () => {
    const hiredFirst = new ApiError(409, {
      status: 409,
      code: "common.state_changed",
      title: "This candidate has already been hired.",
    });
    hire.mockRejectedValueOnce(hiredFirst);
    const client = new QueryClient();
    const invalidate = vi.spyOn(client, "invalidateQueries");
    render(
      <QueryClientProvider client={client}>
        <PersonFormPage candidate={candidate} onCancel={vi.fn()} />
      </QueryClientProvider>,
    );

    await userEvent.click(screen.getByRole("button", { name: "Hire candidate" }));

    await vi.waitFor(() =>
      expect(invalidate).toHaveBeenCalledWith({ queryKey: ["/api/v1/candidates/c1"] }),
    );
    expect(invalidate).toHaveBeenCalledWith({ queryKey: ["/api/v1/candidates"] });
    expect(problem).toHaveBeenCalledWith(hiredFirst);
  });
});
