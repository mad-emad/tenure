// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { Combobox } from "./combobox";

// A laptop answers the fine-pointer query with yes and a phone with no; every other query is no.
function device(kind: "laptop" | "phone") {
  vi.stubGlobal(
    "matchMedia",
    vi.fn((query: string) => ({
      matches: kind === "laptop" && query.includes("pointer: fine"),
      addEventListener: () => undefined,
      removeEventListener: () => undefined,
    })),
  );
}

const companies = [
  { value: "1", label: "Northwind" },
  { value: "2", label: "Southridge" },
];

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe("Combobox: the opening focus of its list", () => {
  it("opens a searchable list ready to type on a laptop", async () => {
    device("laptop");
    render(<Combobox aria-label="Company" options={companies} value={null} onChange={vi.fn()} />);
    await userEvent.click(screen.getByRole("button", { name: "Company" }));
    expect(document.activeElement).toBe(screen.getByPlaceholderText("Search"));
  });

  it("opens a searchable list with its search unfocused on a touch screen", async () => {
    device("phone");
    render(<Combobox aria-label="Company" options={companies} value={null} onChange={vi.fn()} />);
    await userEvent.click(screen.getByRole("button", { name: "Company" }));
    const search = screen.getByPlaceholderText("Search");
    expect(document.activeElement).not.toBe(search);
    expect(search.closest("[data-slot=popover-content]")).toBe(document.activeElement);
  });
});

describe("Combobox: the mark of the chosen row", () => {
  it("marks only the chosen row, so the other rows carry no hidden mark", async () => {
    device("laptop");
    render(<Combobox aria-label="Company" options={companies} value="2" onChange={vi.fn()} />);
    await userEvent.click(screen.getByRole("button", { name: "Company" }));
    expect(screen.getByRole("option", { name: "Northwind" }).querySelector("svg")).toBeNull();
    expect(screen.getByRole("option", { name: "Southridge" }).querySelector("svg")).not.toBeNull();
  });
});
