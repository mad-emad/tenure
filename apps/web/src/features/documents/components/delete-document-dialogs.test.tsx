// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { DeleteDocumentTypeDialog, DeleteFolderDialog } from "./delete-document-dialogs";

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

function renderDialog(dialog: React.ReactNode) {
  render(<QueryClientProvider client={new QueryClient()}>{dialog}</QueryClientProvider>);
}

describe("document settings deletes (X-33, X-32)", () => {
  it("deletes a folder once its name is typed and closes exactly once", async () => {
    const fetch = vi.fn(async () => new Response(null, { status: 204 }));
    vi.stubGlobal("fetch", fetch);
    const onClose = vi.fn();
    renderDialog(<DeleteFolderDialog record={{ id: "f1", name: "Identity" }} onClose={onClose} />);

    const confirm = screen.getByRole("button", { name: "Delete folder" });
    expect(confirm).toHaveProperty("disabled", true);
    await userEvent.type(
      screen.getByRole("textbox", { name: "Type Identity to confirm" }),
      "Identity",
    );
    await userEvent.click(confirm);

    await vi.waitFor(() => expect(onClose).toHaveBeenCalled());
    expect(fetch).toHaveBeenCalledOnce();
    expect(onClose).toHaveBeenCalledOnce();
  });

  it("keeps an in-use refusal in the dialog as a sentence naming the type", async () => {
    const body = {
      status: 409,
      code: "common.in_use",
      title: "In use",
      references: [{ entityType: "EmployeeDocument", count: 3 }],
    };
    vi.stubGlobal(
      "fetch",
      vi.fn(
        async () =>
          new Response(JSON.stringify(body), {
            status: 409,
            headers: { "content-type": "application/problem+json" },
          }),
      ),
    );
    const onClose = vi.fn();
    renderDialog(
      <DeleteDocumentTypeDialog record={{ id: "t1", name: "Passport" }} onClose={onClose} />,
    );

    await userEvent.type(
      screen.getByRole("textbox", { name: "Type Passport to confirm" }),
      "Passport",
    );
    await userEvent.click(screen.getByRole("button", { name: "Delete document type" }));

    expect(
      await screen.findByText("This document type is used by 3 employee documents."),
    ).toBeTruthy();
    expect(onClose).not.toHaveBeenCalled();
  });
});
