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

// ANN-13: a like is a heart with its count and no word; the count is part of the button.
describe("LikeButton", () => {
  it("says whether the viewer liked it and toggles on a press", async () => {
    const onToggle = vi.fn();
    show({ liked: false, count: 0, onToggle });
    const like = screen.getByRole("button", { name: "Like" });
    expect(like.getAttribute("aria-pressed")).toBe("false");
    await userEvent.click(like);
    expect(onToggle).toHaveBeenCalledOnce();
  });

  it("shows no figure for no likes", () => {
    show({ liked: false, count: 0, onToggle: vi.fn() });
    expect(screen.queryByText("0")).toBeNull();
  });

  it("likes on a press of the count too, which is no control of its own", async () => {
    const onToggle = vi.fn();
    show({ liked: true, count: 3, onToggle });
    expect(screen.getAllByRole("button")).toHaveLength(1);
    expect(screen.getByRole("button", { name: "Like, 3 likes" })).toBeTruthy();
    await userEvent.click(screen.getByText("3"));
    expect(onToggle).toHaveBeenCalledOnce();
  });
});
