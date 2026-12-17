// @vitest-environment happy-dom
import { cleanup, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { ApiError } from "@/lib/api/problem";
import { keepDemoReturn, noteDemoSignOut, rawDemoReturn } from "@/lib/demo-return";
import { DemoReturnGate } from "./demo-return";

const api = vi.hoisted(() => ({ startDemo: vi.fn(), switchDemoPerson: vi.fn() }));
vi.mock("@/lib/api/generated/demo/demo", () => api);

const assign = vi.fn();

beforeEach(() => {
  localStorage.clear();
  api.startDemo.mockReset().mockResolvedValue({});
  api.switchDemoPerson.mockReset().mockResolvedValue(undefined);
  assign.mockReset();
  vi.spyOn(window.location, "assign").mockImplementation(assign);
});
afterEach(cleanup);

function renderGate() {
  render(
    <TooltipProvider>
      <DemoReturnGate returning>
        <p>Ordinary form</p>
      </DemoReturnGate>
    </TooltipProvider>,
  );
}

function signedOutAs(person: "hrAdmin" | "teamLead", email: string) {
  keepDemoReturn("key-1", "2099-01-01T00:00:00Z");
  noteDemoSignOut(person, email);
}

// 09-demo.md DEMO-03, DEMO-28: a visitor who signed out of the demo signs back in to it.
describe("DemoReturnGate", () => {
  it("shows the ordinary form to a browser with no demo to return to", () => {
    renderGate();
    expect(screen.getByText("Ordinary form")).toBeTruthy();
  });

  it("fills in and locks who signed out, with nothing to reveal", () => {
    signedOutAs("teamLead", "lead@example.com");
    renderGate();
    const email = screen.getByLabelText<HTMLInputElement>("Email");
    const password = screen.getByLabelText<HTMLInputElement>("Password");
    expect(email.value).toBe("lead@example.com");
    expect(email.disabled).toBe(true);
    expect(password.disabled).toBe(true);
    expect(password.type).toBe("password");
    expect(screen.queryByRole("button", { name: "Show password" })).toBeNull();
  });

  it("signs back in with the demo's own key, as the person who signed out, and opens Home", async () => {
    signedOutAs("teamLead", "lead@example.com");
    renderGate();
    await userEvent.click(screen.getByRole("button", { name: "Sign in" }));
    await waitFor(() => expect(assign).toHaveBeenCalledWith("/home"));
    expect(api.startDemo).toHaveBeenCalledWith(expect.anything(), {
      headers: { "Idempotency-Key": "key-1" },
    });
    expect(api.switchDemoPerson).toHaveBeenCalledWith({ person: "teamLead" });
  });

  it("does not switch for the HR Admin, whom the key already signs in", async () => {
    signedOutAs("hrAdmin", "admin@example.com");
    renderGate();
    await userEvent.click(screen.getByRole("button", { name: "Sign in" }));
    await waitFor(() => expect(assign).toHaveBeenCalledWith("/home"));
    expect(api.switchDemoPerson).not.toHaveBeenCalled();
  });

  it("forgets a demo that has ended and opens the page that says so", async () => {
    signedOutAs("hrAdmin", "admin@example.com");
    api.startDemo.mockRejectedValue(
      new ApiError(401, { status: 401, code: "demo.expired", title: "This demo has ended." }),
    );
    renderGate();
    await userEvent.click(screen.getByRole("button", { name: "Sign in" }));
    await waitFor(() => expect(assign).toHaveBeenCalledWith("/demo/ended"));
    expect(rawDemoReturn()).toBeNull();
  });

  it("gives the ordinary form on request", async () => {
    signedOutAs("hrAdmin", "admin@example.com");
    renderGate();
    await userEvent.click(screen.getByRole("button", { name: "Use another account" }));
    expect(screen.getByText("Ordinary form")).toBeTruthy();
  });
});
