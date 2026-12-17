// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { Dialog, DialogContent, DialogDescription, DialogTitle } from "./dialog";
import { Sheet, SheetContent, SheetDescription, SheetTitle } from "./sheet";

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

function NameDialog() {
  return (
    <Dialog open>
      <DialogContent>
        <DialogTitle>Add department</DialogTitle>
        <DialogDescription>Departments group people.</DialogDescription>
        <input aria-label="Name" />
      </DialogContent>
    </Dialog>
  );
}

function NameSheet() {
  return (
    <Sheet open>
      <SheetContent>
        <SheetTitle>Filters</SheetTitle>
        <SheetDescription>Narrow the list.</SheetDescription>
        <input type="hidden" name="page" />
        <input aria-label="Search" />
      </SheetContent>
    </Sheet>
  );
}

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe("the opening focus of dialogs and drawers", () => {
  it("puts a dialog's first field in focus where a keyboard is at hand", () => {
    device("laptop");
    render(<NameDialog />);
    expect(document.activeElement).toBe(screen.getByRole("textbox", { name: "Name" }));
  });

  it("leaves a dialog's fields alone on a touch screen, so no keyboard comes up", () => {
    device("phone");
    render(<NameDialog />);
    expect(document.activeElement).toBe(screen.getByRole("dialog"));
  });

  it("does the same for a drawer, passing over a hidden field", () => {
    device("laptop");
    const { unmount } = render(<NameSheet />);
    expect(document.activeElement).toBe(screen.getByRole("textbox", { name: "Search" }));
    unmount();
    device("phone");
    render(<NameSheet />);
    expect(document.activeElement).toBe(screen.getByRole("dialog"));
  });
});
