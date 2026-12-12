// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { NuqsTestingAdapter } from "nuqs/adapters/testing";
import { afterEach, describe, expect, it, vi } from "vitest";
import { FeedbackPage } from "./feedback-page";

vi.mock("@/lib/api/generated/hiring/hiring", () => ({
  useListMyFeedbackRequests: () => ({
    isPending: false,
    isError: false,
    data: { items: [], total: 0, page: 1, pageSize: 20 },
  }),
  useCreateCandidateTask: () => ({ mutateAsync: vi.fn() }),
  useUpdateCandidateTask: () => ({ mutateAsync: vi.fn() }),
  useDeleteCandidateTask: () => ({ mutateAsync: vi.fn() }),
  useRecordCandidateTaskFeedback: () => ({ mutateAsync: vi.fn() }),
}));
vi.mock("@/lib/api/generated/people/people", () => ({
  useListDirectory: () => ({ data: undefined, isFetching: false }),
}));
vi.mock("@/lib/session/session-provider", () => ({
  useSession: () => ({ organization: { isDemo: false, timeZone: "UTC", currency: "USD" } }),
}));
vi.mock("../hooks/use-invalidate-hiring", () => ({ useInvalidateHiring: () => vi.fn() }));

afterEach(cleanup);

describe("FeedbackPage (A11Y-07, UI-43)", () => {
  it("labels the search box and shows an empty state, then a clearable no-results state", async () => {
    render(
      <NuqsTestingAdapter hasMemory>
        <FeedbackPage />
      </NuqsTestingAdapter>,
    );
    expect(screen.getByText("No one has asked you for feedback yet.")).toBeTruthy();

    await userEvent.type(screen.getByLabelText("Search feedback requests"), "zz");
    expect(await screen.findByText("No feedback requests match these filters.")).toBeTruthy();
    await userEvent.click(screen.getByRole("button", { name: "Clear filters" }));
    expect(await screen.findByText("No one has asked you for feedback yet.")).toBeTruthy();
  });
});
