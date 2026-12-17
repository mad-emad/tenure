// @vitest-environment happy-dom
import { zodResolver } from "@hookform/resolvers/zod";
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { afterEach, describe, expect, it, vi } from "vitest";
import { z } from "zod";
import { ApiError, applyProblemDetails } from "@/lib/api/problem";
import { Field } from "./field";
import { FormDialog } from "./form-dialog";

const schema = z.object({ name: z.string().trim().min(1, "Enter a name.") });
type Values = z.infer<typeof schema>;

function DepartmentDialog({ save }: { save: (values: Values) => Promise<void> }) {
  const [open, setOpen] = useState(true);
  const form = useForm<Values>({ resolver: zodResolver(schema), defaultValues: { name: "" } });
  return (
    <>
      <output>{open ? "open" : "closed"}</output>
      <FormDialog
        open={open}
        onOpenChange={setOpen}
        title="Add department"
        form={form}
        submitLabel="Add department"
        onSubmit={async (values) => {
          try {
            await save(values);
            setOpen(false);
          } catch (error) {
            applyProblemDetails(form, error);
          }
        }}
      >
        <Field variant="text" control={form.control} name="name" label="Name" required />
      </FormDialog>
    </>
  );
}

afterEach(cleanup);

describe("FormDialog (UI-45, WEB-26)", () => {
  it("opens on a touch screen without putting the focus in its first field", () => {
    vi.stubGlobal(
      "matchMedia",
      vi.fn(() => ({ matches: false, addEventListener: vi.fn(), removeEventListener: vi.fn() })),
    );
    render(<DepartmentDialog save={vi.fn(async () => undefined)} />);
    expect(document.activeElement).not.toBe(screen.getByRole("textbox", { name: /Name/ }));
    vi.unstubAllGlobals();
  });

  it("opens ready to type in its first field where a keyboard is at hand", () => {
    render(<DepartmentDialog save={vi.fn(async () => undefined)} />);
    expect(document.activeElement).toBe(screen.getByRole("textbox", { name: /Name/ }));
  });

  it("shows a schema error on the field without calling the server", async () => {
    const save = vi.fn(async () => undefined);
    render(<DepartmentDialog save={save} />);
    await userEvent.click(screen.getByRole("button", { name: "Add department" }));
    expect(await screen.findByText("Enter a name.")).toBeTruthy();
    expect(save).not.toHaveBeenCalled();
  });

  it("puts the server's field error on its field and stays open", async () => {
    const save = vi.fn(async () => {
      throw new ApiError(400, {
        code: "common.validation_failed",
        title: "Check the highlighted fields.",
        errors: { name: ["A department with this name already exists."] },
      });
    });
    render(<DepartmentDialog save={save} />);
    await userEvent.type(screen.getByRole("textbox", { name: /Name/ }), "Finance");
    await userEvent.click(screen.getByRole("button", { name: "Add department" }));
    const message = await screen.findByText("A department with this name already exists.");
    const input = screen.getByRole("textbox", { name: /Name/ });
    expect(input.getAttribute("aria-invalid")).toBe("true");
    expect(input.getAttribute("aria-describedby")).toContain(message.id);
    // The modal hides the page behind it from assistive technology, so the probe is read hidden.
    expect(screen.getByRole("status", { hidden: true }).textContent).toBe("open");
  });

  it("shows any other refusal as the form's own error", async () => {
    const save = vi.fn(async () => {
      throw new ApiError(409, { code: "departments.locked", title: "This department is locked." });
    });
    render(<DepartmentDialog save={save} />);
    await userEvent.type(screen.getByRole("textbox", { name: /Name/ }), "Finance");
    await userEvent.click(screen.getByRole("button", { name: "Add department" }));
    expect(await screen.findByText("This department is locked.")).toBeTruthy();
  });

  it("closes when the save succeeds", async () => {
    render(<DepartmentDialog save={async () => undefined} />);
    await userEvent.type(screen.getByRole("textbox", { name: /Name/ }), "Finance");
    await userEvent.click(screen.getByRole("button", { name: "Add department" }));
    await vi.waitFor(() => expect(screen.getByRole("status").textContent).toBe("closed"));
  });
});
