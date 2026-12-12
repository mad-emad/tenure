// @vitest-environment happy-dom
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { CandidateTaskResponse } from "@/lib/api/generated/model";
import { ApiError } from "@/lib/api/problem";
import { TaskCard } from "./candidate-tasks";

const remove = vi.fn();
const refresh = vi.fn(() => Promise.resolve());

vi.mock("@/lib/api/generated/hiring/hiring", () => ({
  useCreateCandidateTask: () => ({ mutateAsync: vi.fn() }),
  useUpdateCandidateTask: () => ({ mutateAsync: vi.fn() }),
  useDeleteCandidateTask: () => ({ mutateAsync: remove }),
  useRecordCandidateTaskFeedback: () => ({ mutateAsync: vi.fn() }),
}));
vi.mock("@/lib/api/generated/people/people", () => ({
  useListDirectory: () => ({ data: undefined, isFetching: false }),
}));
vi.mock("@/lib/session/session-provider", () => ({
  useSession: () => ({ organization: { isDemo: false, timeZone: "UTC", currency: "USD" } }),
}));
vi.mock("../hooks/use-invalidate-hiring", () => ({ useInvalidateHiring: () => refresh }));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

const task: CandidateTaskResponse = {
  id: "t1",
  candidateId: "c1",
  name: "Portfolio review",
  description: "",
  startsOn: "2027-03-01",
  endsOn: "2027-03-02",
  feedbackProvider: null,
  status: "notStarted",
  feedback: "",
  canEdit: true,
  canDelete: true,
  canRecordFeedback: false,
};

describe("TaskCard (HIRE-05, X-43)", () => {
  it("reloads the candidate when deleting is refused because the candidate was hired", async () => {
    remove.mockRejectedValueOnce(
      new ApiError(409, { status: 409, code: "common.state_changed", title: "Hired meanwhile." }),
    );
    render(<TaskCard task={task} />);

    await userEvent.click(screen.getByRole("button", { name: "Delete task" }));
    const dialog = screen.getByRole("dialog", { name: "Delete Portfolio review?" });
    await userEvent.click(within(dialog).getByRole("button", { name: "Delete task" }));

    await vi.waitFor(() => expect(refresh).toHaveBeenCalledOnce());
    expect(within(dialog).getByText("Hired meanwhile.")).toBeTruthy();
  });
});
