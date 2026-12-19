// @vitest-environment happy-dom
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { DemoPersonCard } from "@/lib/api/generated/model";
import { ReadyScreen } from "./ready-screen";

const person = (key: DemoPersonCard["person"], name: string, summary: string): DemoPersonCard => ({
  person: key,
  name,
  jobTitle: `${name}'s job`,
  accountKind: key === "hrAdmin" ? "admin" : "employee",
  summary,
  pictureUrl: null,
});

const people = [
  person("hrAdmin", "Lina Haddad", "Sees the whole company."),
  person("teamLead", "Mateo Fernández", "Runs the Platform team."),
  person("contributor", "Amara Okafor", "Checks in and requests leave."),
];

function renderReady(props: Partial<Parameters<typeof ReadyScreen>[0]> = {}) {
  const onEnter = vi.fn(() => Promise.resolve());
  render(
    <ReadyScreen
      people={people}
      expiresAt="2099-01-01T00:00:00Z"
      current={undefined}
      utc={false}
      onEnter={onEnter}
      {...props}
    />,
  );
  return onEnter;
}

afterEach(cleanup);

describe("ReadyScreen", () => {
  it("offers the three people as one choice, the HR Admin first", () => {
    renderReady();
    expect(screen.getAllByRole("radio")).toHaveLength(3);
    expect(screen.getByRole<HTMLInputElement>("radio", { name: /Lina Haddad/ }).checked).toBe(true);
  });

  it("enters as the chosen person (DEMO-15)", async () => {
    const onEnter = renderReady();
    fireEvent.click(screen.getByRole("radio", { name: /Amara Okafor/ }));
    fireEvent.click(screen.getByRole("button", { name: "Enter as Amara" }));
    await waitFor(() => {
      expect(onEnter).toHaveBeenCalledExactlyOnceWith("contributor");
    });
  });

  it("opens on the person a live session is viewing as (DEMO-16)", () => {
    renderReady({ current: "teamLead", utc: true });
    expect(screen.getByRole("button", { name: "Enter as Mateo" })).toBeTruthy();
    expect(screen.getByText(/Times are shown in UTC\./)).toBeTruthy();
  });
});
