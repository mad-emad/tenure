// @vitest-environment happy-dom
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { ExitDetailResponse } from "@/lib/api/generated/model";
import { ExitForm } from "./exit-form";

const update = vi.fn((input: { id: string }) =>
  Promise.resolve({ id: input.id, employee: { id: "e1" } }),
);

vi.mock("@/lib/api/generated/exits/exits", () => ({
  useFileResignation: () => ({ mutateAsync: vi.fn() }),
  useFileTermination: () => ({ mutateAsync: vi.fn() }),
  useUpdateExit: () => ({ mutateAsync: update }),
}));
vi.mock("@/lib/api/generated/people/people", () => ({
  useListDirectory: () => ({ data: undefined, isFetching: false }),
}));
vi.mock("@/lib/session/session-provider", () => ({
  useSession: () => ({
    organization: { isDemo: false, timeZone: "UTC", currency: "USD" },
    user: { employeeId: "admin" },
  }),
}));
vi.mock("../hooks/use-invalidate-exits", () => ({
  useInvalidateExits: () => () => Promise.resolve(),
}));

afterEach(() => {
  cleanup();
  vi.clearAllMocks();
});

// oxlint-disable-next-line typescript/no-unsafe-type-assertion -- the form reads only these fields
const termination = {
  id: "x1",
  employee: { id: "e1", name: "Bogdan Ilie" },
  kind: "termination",
  lastWorkingDate: "2027-03-31",
  reason: "Role ends.",
  discussedWithEmployee: true,
} as ExitDetailResponse;

describe("ExitForm (A11Y-07)", () => {
  it("asks whether it was discussed in a radio group and sends a boolean", async () => {
    render(<ExitForm record={termination} termination close={vi.fn()} />);

    // The group's own name comes from the shared FieldFrame (reported to the integrator); the
    // radios are real radios in a radio group, each named by its answer.
    const group = screen.getByRole("radiogroup");
    expect(within(group).getByRole("radio", { name: "Yes" }).getAttribute("aria-checked")).toBe(
      "true",
    );
    await userEvent.click(within(group).getByRole("radio", { name: "No" }));
    await userEvent.click(screen.getByRole("button", { name: "Save changes" }));

    await vi.waitFor(() =>
      expect(update).toHaveBeenCalledWith({
        id: "x1",
        data: { lastWorkingDate: "2027-03-31", reason: "Role ends.", discussedWithEmployee: false },
      }),
    );
  });
});
