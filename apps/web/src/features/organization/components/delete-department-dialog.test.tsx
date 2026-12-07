// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { DeleteDepartmentDialog } from "./delete-department-dialog";

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe("DeleteDepartmentDialog (X-33)", () => {
  it("deletes once the name is typed and closes exactly once", async () => {
    const fetch = vi.fn(async () => new Response(null, { status: 204 }));
    vi.stubGlobal("fetch", fetch);
    const onClose = vi.fn();
    render(
      <QueryClientProvider client={new QueryClient()}>
        <DeleteDepartmentDialog
          department={{ id: "d1", name: "Research", description: "", peopleCount: 0 }}
          onClose={onClose}
        />
      </QueryClientProvider>,
    );

    await userEvent.type(
      screen.getByRole("textbox", { name: "Type Research to confirm" }),
      "Research",
    );
    await userEvent.click(screen.getByRole("button", { name: "Delete department" }));

    await vi.waitFor(() => expect(onClose).toHaveBeenCalled());
    expect(fetch).toHaveBeenCalledOnce();
    expect(onClose).toHaveBeenCalledOnce();
  });
});
