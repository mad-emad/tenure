// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { ApiError } from "@/lib/api/problem";
import { ConfirmDialog, typedNameMatches } from "./confirm-dialog";

afterEach(cleanup);

function renderTyped(onConfirm: () => Promise<unknown>) {
  const onOpenChange = vi.fn<(open: boolean) => void>();
  render(
    <ConfirmDialog
      open
      onOpenChange={onOpenChange}
      title="Delete department Research?"
      description="This cannot be undone."
      confirmLabel="Delete department"
      variant="typed"
      recordName="Research"
      onConfirm={onConfirm}
    />,
  );
  return onOpenChange;
}

describe("typedNameMatches (UI-29)", () => {
  it("ignores outer spaces and letter case only", () => {
    expect(typedNameMatches("  research ", "Research")).toBe(true);
    expect(typedNameMatches("Researc", "Research")).toBe(false);
    expect(typedNameMatches("Re search", "Research")).toBe(false);
  });
});

describe("ConfirmDialog typed (UI-28, UI-29)", () => {
  it("enables the action only once the name is typed, then runs it and closes", async () => {
    const onConfirm = vi.fn(async () => undefined);
    const onOpenChange = renderTyped(onConfirm);
    const confirm = screen.getByRole("button", { name: "Delete department" });
    expect(confirm.hasAttribute("disabled")).toBe(true);
    await userEvent.type(
      screen.getByRole("textbox", { name: "Type Research to confirm" }),
      "research",
    );
    expect(confirm.hasAttribute("disabled")).toBe(false);
    await userEvent.click(confirm);
    expect(onConfirm).toHaveBeenCalledOnce();
    await vi.waitFor(() => expect(onOpenChange).toHaveBeenCalledWith(false));
  });

  it("stays open with the refusal when the action fails", async () => {
    const onOpenChange = renderTyped(async () => {
      throw new ApiError(409, { code: "common.in_use", title: "Research still has people." });
    });
    await userEvent.type(
      screen.getByRole("textbox", { name: "Type Research to confirm" }),
      "Research",
    );
    await userEvent.click(screen.getByRole("button", { name: "Delete department" }));
    expect(await screen.findByRole("alert")).toBeTruthy();
    expect(onOpenChange).not.toHaveBeenCalled();
  });
});
