// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { ApiError } from "@/lib/api/problem";
import { Comments, type CommentsProps } from "./comments";

// 05-architecture.md WEB-26, 10-interface.md UI-47: a refusal that names no field is shown on
// the comment form itself, not dropped.

function renderComments(onAdd: CommentsProps["onAdd"]): void {
  render(
    <Comments
      comments={[]}
      names={{}}
      mentions={{ people: [], onSearch: () => undefined }}
      canComment
      onAdd={onAdd}
      onEdit={() => Promise.resolve()}
      onDelete={() => Promise.resolve()}
    />,
  );
}

afterEach(cleanup);

describe("Comments (WEB-26)", () => {
  it("shows a server refusal without a field on the form", async () => {
    const onAdd = vi.fn(() =>
      Promise.reject(
        new ApiError(403, {
          status: 403,
          code: "announcements.comments_closed",
          title: "Comments are closed on this announcement.",
        }),
      ),
    );
    renderComments(onAdd);
    await userEvent.type(screen.getByRole("textbox", { name: "Add a comment" }), "Welcome aboard");
    await userEvent.click(screen.getByRole("button", { name: "Comment" }));
    expect(onAdd).toHaveBeenCalledWith("Welcome aboard", null);
    expect((await screen.findByRole("alert")).textContent).toBe(
      "Comments are closed on this announcement.",
    );
  });
});
