// @vitest-environment happy-dom
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { PictureDialog } from "./own-profile-dialogs";

const remove = vi.fn(() => Promise.resolve());

vi.mock("@/lib/api/generated/people/people", () => ({
  useChangeMyPicture: () => ({ mutateAsync: vi.fn(), isPending: false }),
  useRemoveMyPicture: () => ({ mutateAsync: remove, isPending: false }),
  useUpdateMyProfile: () => ({ mutateAsync: vi.fn(), isPending: false }),
}));
vi.mock("@/lib/session/session-provider", () => ({
  useSession: () => ({ organization: { isDemo: false } }),
}));
vi.mock("../hooks/use-invalidate-people", () => ({ useInvalidatePeople: () => vi.fn() }));
vi.mock("@/components/shared/notify", () => ({
  notify: { success: vi.fn(), problem: vi.fn() },
}));

afterEach(() => {
  cleanup();
  remove.mockClear();
});

const profile = { id: "p1", pictureUrl: "/api/v1/files/f1" };

describe("PictureDialog (X-33)", () => {
  it("asks before removing the picture and removes it only once confirmed", async () => {
    const onClose = vi.fn();
    render(<PictureDialog profile={profile} onClose={onClose} />);

    await userEvent.click(screen.getByRole("button", { name: "Remove picture" }));
    expect(remove).not.toHaveBeenCalled();
    const confirm = screen.getByRole("dialog", { name: "Remove your picture?" });
    expect(confirm).toBeTruthy();

    await userEvent.click(within(confirm).getByRole("button", { name: "Remove picture" }));
    await vi.waitFor(() => expect(remove).toHaveBeenCalledOnce());
    expect(onClose).toHaveBeenCalled();
  });
});
