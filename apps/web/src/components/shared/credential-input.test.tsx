// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { CredentialInput } from "./credential-input";

afterEach(cleanup);

describe("CredentialInput", () => {
  it("reveals and hides the same password field without submitting the form", async () => {
    const user = userEvent.setup();
    const submit = vi.fn();
    render(
      <TooltipProvider>
        <form onSubmit={submit}>
          <label htmlFor="pass">Password</label>
          <CredentialInput
            type="password"
            id="pass"
            label="Password"
            autoComplete="current-password"
          />
        </form>
      </TooltipProvider>,
    );
    const field = screen.getByLabelText("Password");
    await user.type(field, "sample");
    await user.tab();
    const toggle = screen.getByRole("button", { name: "Show password" });
    expect(document.activeElement).toBe(toggle);
    expect(toggle.getAttribute("aria-controls")).toBe("pass");
    await user.keyboard("{Enter}");
    expect(screen.getByLabelText("Password")).toBe(field);
    expect(field.getAttribute("type")).toBe("text");
    expect(screen.getByDisplayValue("sample")).toBe(field);
    await user.click(screen.getByRole("button", { name: "Hide password" }));
    expect(field.getAttribute("type")).toBe("password");
    expect(field.getAttribute("autocomplete")).toBe("current-password");
    expect(submit).not.toHaveBeenCalled();
  });

  it("keeps the username autofill hint and has no visibility toggle for email", () => {
    render(<CredentialInput type="email" label="Email" autoComplete="username" />);
    expect(screen.getByRole("textbox").getAttribute("autocomplete")).toBe("username");
    expect(screen.queryByRole("button")).toBeNull();
  });
});
