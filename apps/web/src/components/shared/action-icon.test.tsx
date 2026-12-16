// @vitest-environment happy-dom
import { cleanup, render } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";
import { ActionIcon } from "./action-icon";

afterEach(cleanup);

function drawn(label: string) {
  const { container } = render(<ActionIcon label={label} />);
  const icon = container.querySelector("svg");
  cleanup();
  return icon;
}

// 10-interface.md section 5: a button's icon follows the first word of its label.
describe("ActionIcon", () => {
  it("draws the same icon for the same verb, whatever follows it", () => {
    expect(drawn("Submit request")?.innerHTML).toBe(drawn("Submit")?.innerHTML);
    expect(drawn("Add department")?.innerHTML).toBe(drawn("New folder")?.innerHTML);
    expect(drawn("Submit request")?.innerHTML).not.toBe(drawn("Approve")?.innerHTML);
  });

  it("turns the send arrow with the reading direction and leaves other icons alone", () => {
    expect(drawn("Submit request")?.classList.contains("rtl:rotate-180")).toBe(true);
    expect(drawn("Save changes")?.classList.contains("rtl:rotate-180")).toBe(false);
  });

  it("is hidden from a screen reader, which has the label", () => {
    expect(drawn("Delete")?.getAttribute("aria-hidden")).toBe("true");
  });
});
