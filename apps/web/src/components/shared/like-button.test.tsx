// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { LikeButton } from "./like-button";

afterEach(cleanup);

function show(props: Parameters<typeof LikeButton>[0]) {
  return render(
    <TooltipProvider>
      <LikeButton {...props} />
    </TooltipProvider>,
  );
}

// ANN-13: a like is a heart with its count and no word.
describe("LikeButton", () => {
  it("says whether the viewer liked it and toggles on a press", async () => {
    const onToggle = vi.fn();
    show({ liked: false, count: 2, onToggle });
    const like = screen.getByRole("button", { name: "Like" });
    expect(like.getAttribute("aria-pressed")).toBe("false");
    await userEvent.click(like);
    expect(onToggle).toHaveBeenCalledOnce();
  });

  it("shows no figure for no likes and plain text when nobody can be listed", () => {
    const { rerender } = show({ liked: false, count: 0, onToggle: vi.fn() });
    expect(screen.queryByText("0")).toBeNull();
    rerender(
      <TooltipProvider>
        <LikeButton liked count={3} onToggle={vi.fn()} />
      </TooltipProvider>,
    );
    expect(screen.getByText("3")).toBeTruthy();
    expect(screen.getAllByRole("button")).toHaveLength(1);
  });

  it("opens who liked it from the count, named for a screen reader", async () => {
    const onShowLikes = vi.fn();
    show({ liked: true, count: 1, onToggle: vi.fn(), onShowLikes });
    await userEvent.click(screen.getByRole("button", { name: "1 like. Show who liked it" }));
    expect(onShowLikes).toHaveBeenCalledOnce();
  });
});
