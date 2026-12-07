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

// The dates need the signed-in session's time zone; these tests are about order and actions.
vi.mock("./format", () => ({ DateText: ({ value }: { value: string }) => value }));

const comment = (id: string, createdAt: string) => ({
  id,
  parentId: null,
  createdAt,
  author: { displayName: `Author ${id}`, pictureUrl: null },
  body: `Note ${id}`,
  editedAt: null,
  can: { edit: false, delete: false },
});

describe("Comments without replies (PPL-70, PPL-73)", () => {
  it("offers no reply and lists the newest comment first", () => {
    render(
      <Comments
        comments={[comment("old", "2026-12-01T10:00:00Z"), comment("new", "2026-12-02T10:00:00Z")]}
        names={{}}
        mentions={{ people: [], onSearch: () => undefined }}
        canComment
        replies={false}
        order="newestFirst"
        onAdd={() => Promise.resolve()}
        onEdit={() => Promise.resolve()}
        onDelete={() => Promise.resolve()}
      />,
    );
    expect(screen.queryByRole("button", { name: "Reply" })).toBeNull();
    expect(screen.getAllByText(/^Note /).map((note) => note.textContent)).toEqual([
      "Note new",
      "Note old",
    ]);
  });
});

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
