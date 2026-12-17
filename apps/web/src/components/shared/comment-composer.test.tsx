// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { CommentComposer } from "./comment-composer";

afterEach(cleanup);

function renderComposer(onSubmit: (body: string) => Promise<unknown>, onCancel?: () => void) {
  render(
    <CommentComposer
      label="Add a comment"
      submitLabel="Comment"
      names={{}}
      mentions={{ people: [], onSearch: () => undefined }}
      onSubmit={onSubmit}
      onCancel={onCancel}
    />,
  );
}

// The comment box of every feed: one field with the send arrow inside it.
describe("CommentComposer", () => {
  it("keeps the send button inside the field, as an icon with the label as its name", () => {
    renderComposer(() => Promise.resolve());
    const field = screen.getByRole("textbox", { name: "Add a comment" });
    const send = screen.getByRole("button", { name: "Comment" });
    expect(send.textContent).toBe("");
    expect(send.querySelector("svg")).not.toBeNull();
    expect(send.closest(".relative")?.contains(field)).toBe(true);
    expect(send.className).toContain("absolute");
    expect(field.getAttribute("placeholder")).toBe("Add a comment…");
    expect(field.getAttribute("rows")).toBe("1");
  });

  it("sends the trimmed text and empties the field", async () => {
    const onSubmit = vi.fn(() => Promise.resolve());
    renderComposer(onSubmit);
    const field = screen.getByRole<HTMLTextAreaElement>("textbox", { name: "Add a comment" });
    await userEvent.type(field, "  Well done  ");
    await userEvent.click(screen.getByRole("button", { name: "Comment" }));
    expect(onSubmit).toHaveBeenCalledWith("Well done");
    expect(field.value).toBe("");
  });

  it("sends nothing while the field is empty, and says why", async () => {
    const onSubmit = vi.fn(() => Promise.resolve());
    renderComposer(onSubmit);
    await userEvent.click(screen.getByRole("button", { name: "Comment" }));
    expect(onSubmit).not.toHaveBeenCalled();
    expect(await screen.findByText("Write a comment.")).toBeTruthy();
  });
});
