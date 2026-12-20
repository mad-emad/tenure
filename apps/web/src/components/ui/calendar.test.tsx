// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it } from "vitest";
import { Calendar } from "./calendar";

afterEach(cleanup);

describe("two-month calendar navigation", () => {
  it("moves both months by one with the next and previous buttons", async () => {
    const user = userEvent.setup();
    render(<Calendar mode="range" numberOfMonths={2} defaultMonth={new Date(2026, 0, 1)} />);
    expect(screen.getByText("February 2026")).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Next month" }));
    expect(screen.getByText("March 2026")).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Previous month" }));
    await user.click(screen.getByRole("button", { name: "Previous month" }));
    expect(screen.getByText("January 2026")).toBeTruthy();
  });
});
