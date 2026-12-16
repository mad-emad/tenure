// @vitest-environment happy-dom
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { FigureStrip } from "./figure-strip";

afterEach(cleanup);

describe("FigureStrip", () => {
  it("lists each figure under its label and keeps a plain figure out of the tab order", () => {
    render(
      <FigureStrip
        label="Requests by status"
        figures={[
          { label: "Waiting", value: 2, note: "of 5" },
          { label: "Paid", value: 3 },
        ]}
      />,
    );
    const items = within(screen.getByRole("list", { name: "Requests by status" })).getAllByRole(
      "listitem",
    );
    expect(items.map((item) => item.textContent)).toEqual(["Waiting2of 5", "Paid3"]);
    expect(screen.queryByRole("button")).toBeNull();
  });

  it("makes a figure a toggle that says which one is on", async () => {
    const onPress = vi.fn();
    render(
      <FigureStrip
        label="Requests by status"
        figures={[
          { label: "Waiting", value: 2, onPress, pressed: true },
          { label: "Paid", value: 3, onPress: vi.fn() },
        ]}
      />,
    );
    const waiting = screen.getByRole("button", { name: /Waiting/ });
    expect(waiting.getAttribute("aria-pressed")).toBe("true");
    expect(screen.getByRole("button", { name: /Paid/ }).getAttribute("aria-pressed")).toBe("false");
    await userEvent.click(waiting);
    expect(onPress).toHaveBeenCalledOnce();
  });
});
