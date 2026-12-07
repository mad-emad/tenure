// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { SamplePicker } from "./sample-picker";

afterEach(cleanup);

const samples = [
  { key: "sample/avatar-1.png", label: "Sample 1" },
  { key: "sample/avatar-2.png", label: "Sample 2" },
];

describe("SamplePicker (DEMO-43)", () => {
  it("offers each sample under 'Choose a sample file' and picks its key", async () => {
    const onPick = vi.fn();
    render(<SamplePicker samples={samples} onPick={onPick} />);
    expect(screen.getByRole("group", { name: "Choose a sample file" })).toBeTruthy();
    await userEvent.click(screen.getByRole("button", { name: "Sample 2" }));
    expect(onPick).toHaveBeenCalledWith("sample/avatar-2.png");
  });

  it("offers nothing while a pick is being sent", () => {
    render(<SamplePicker samples={samples} onPick={vi.fn()} pending />);
    expect(screen.getAllByRole("button").every((button) => button.hasAttribute("disabled"))).toBe(
      true,
    );
  });
});
