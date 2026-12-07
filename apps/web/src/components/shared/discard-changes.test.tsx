// @vitest-environment happy-dom
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { useDiscardChanges } from "./discard-changes";

afterEach(cleanup);

function Harness({ dirty, leave }: { dirty: boolean; leave: () => void }) {
  const { cancel, dialog } = useDiscardChanges(dirty, leave);
  return (
    <>
      <button type="button" onClick={cancel}>
        Cancel
      </button>
      {dialog}
    </>
  );
}

describe("useDiscardChanges (UI-47)", () => {
  it("leaves at once when nothing changed", async () => {
    const leave = vi.fn();
    render(<Harness dirty={false} leave={leave} />);
    await userEvent.click(screen.getByRole("button", { name: "Cancel" }));
    expect(leave).toHaveBeenCalledOnce();
    expect(screen.queryByRole("dialog")).toBeNull();
  });

  it("asks before leaving with unsaved changes, and stays when the answer is no", async () => {
    const leave = vi.fn();
    render(<Harness dirty leave={leave} />);
    await userEvent.click(screen.getByRole("button", { name: "Cancel" }));
    expect(screen.getByRole("dialog", { name: "Discard changes?" })).toBeTruthy();
    expect(leave).not.toHaveBeenCalled();
    await userEvent.click(
      within(screen.getByRole("dialog")).getByRole("button", { name: "Cancel" }),
    );
    expect(leave).not.toHaveBeenCalled();
  });

  it("leaves once the discard is confirmed", async () => {
    const leave = vi.fn();
    render(<Harness dirty leave={leave} />);
    await userEvent.click(screen.getByRole("button", { name: "Cancel" }));
    await userEvent.click(screen.getByRole("button", { name: "Discard changes" }));
    await vi.waitFor(() => expect(leave).toHaveBeenCalledOnce());
  });
});
