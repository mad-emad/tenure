// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { CommentActions } from "./comment-actions";

afterEach(cleanup);

describe("CommentActions", () => {
  it("shows nothing when the viewer may do nothing", () => {
    render(
      <CommentActions
        can={{ edit: false, delete: false }}
        onEdit={() => undefined}
        onDelete={() => undefined}
      />,
    );
    expect(screen.queryByRole("button")).toBeNull();
  });

  it("puts a single allowed action out as its own button, with no menu", async () => {
    const onDelete = vi.fn();
    render(
      <TooltipProvider>
        <CommentActions
          can={{ edit: false, delete: true }}
          onEdit={() => undefined}
          onDelete={onDelete}
        />
      </TooltipProvider>,
    );
    expect(screen.queryByRole("button", { name: "Comment actions" })).toBeNull();
    await userEvent.click(screen.getByRole("button", { name: "Delete comment" }));
    expect(onDelete).toHaveBeenCalledOnce();
  });

  it("opens a menu when there is a choice", async () => {
    const onEdit = vi.fn();
    render(
      <CommentActions
        can={{ edit: true, delete: true }}
        onEdit={onEdit}
        onDelete={() => undefined}
      />,
    );
    expect(screen.queryByRole("button", { name: "Delete comment" })).toBeNull();
    await userEvent.click(screen.getByRole("button", { name: "Comment actions" }));
    await userEvent.click(await screen.findByRole("menuitem", { name: "Edit" }));
    expect(onEdit).toHaveBeenCalledOnce();
  });
});
