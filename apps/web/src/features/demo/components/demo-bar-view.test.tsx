// @vitest-environment happy-dom
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { GetDemoResponse } from "@/lib/api/generated/model";
import { DemoBarView } from "./demo-bar-view";

// 07-testing.md TEST-36: the demo bar switches between the three demo people (09-demo.md §4.3).

afterEach(cleanup);

const demo = (overrides: Partial<GetDemoResponse> = {}): GetDemoResponse => ({
  currentPerson: "hrAdmin",
  expiresAt: "2027-03-10T16:22:00Z",
  changesLeft: 1000,
  people: [
    {
      person: "hrAdmin",
      name: "Amara Okafor",
      jobTitle: "Head of People",
      accountKind: "admin",
      summary: "",
      pictureUrl: null,
    },
    {
      person: "teamLead",
      name: "Mateo Fernández",
      jobTitle: "Engineering Lead, Platform",
      accountKind: "employee",
      summary: "",
      pictureUrl: null,
    },
    {
      person: "contributor",
      name: "Lina Haddad",
      jobTitle: "Software Engineer, Platform",
      accountKind: "employee",
      summary: "",
      pictureUrl: null,
    },
  ],
  ...overrides,
});

const now = new Date("2027-03-10T12:42:00Z");

function renderBar(data: GetDemoResponse, onSwitch = vi.fn(), onStartOver = vi.fn()) {
  render(
    <DemoBarView
      demo={data}
      now={now}
      switching={false}
      announcement=""
      onSwitch={onSwitch}
      onStartOver={onStartOver}
    />,
  );
  return { onSwitch, onStartOver };
}

describe("DemoBarView", () => {
  it("is a labelled region that says who the visitor is and how long is left", () => {
    renderBar(demo());
    const region = screen.getByRole("region", { name: "Demo controls" });
    expect(
      within(region).getByRole("button", { name: /Viewing as Amara Okafor · HR Admin/ }),
    ).toBeTruthy();
    expect(within(region).getByText("Deleted in 3 h 40 min")).toBeTruthy();
  });

  it("offers the other two people and switches to the one chosen", async () => {
    const user = userEvent.setup();
    const { onSwitch } = renderBar(demo());

    await user.click(screen.getByRole("button", { name: /Viewing as Amara Okafor/ }));
    const items = screen.getAllByRole("menuitem").map((item) => item.textContent);
    // Start over is in the menu too; CSS shows it there only below `lg`, with the time left as a
    // running clock on a tablet.
    expect(items).toEqual([
      "Mateo Fernández · Team lead",
      "Lina Haddad · Contributor",
      expect.stringMatching(/^Start over\d{2,}:\d{2}:\d{2}$/),
    ]);
    expect(screen.getByRole("menuitem", { name: "Start over" })).toBeTruthy();
    await user.click(screen.getByRole("menuitem", { name: "Lina Haddad · Contributor" }));

    expect(onSwitch).toHaveBeenCalledWith("contributor");
  });

  it("offers the HR Admin back to the team lead", async () => {
    const user = userEvent.setup();
    const { onSwitch } = renderBar(demo({ currentPerson: "teamLead" }));

    await user.click(
      screen.getByRole("button", { name: /Viewing as Mateo Fernández · Team lead/ }),
    );
    await user.click(screen.getByRole("menuitem", { name: "Amara Okafor · HR Admin" }));

    expect(onSwitch).toHaveBeenCalledWith("hrAdmin");
  });

  it("starts over from its button", async () => {
    const user = userEvent.setup();
    const { onStartOver } = renderBar(demo());

    await user.click(screen.getByRole("button", { name: "Start over" }));

    expect(onStartOver).toHaveBeenCalledOnce();
  });

  it("says when the changes are used up", () => {
    renderBar(demo({ changesLeft: 0 }));
    expect(
      screen.getByText("This demo has reached its limit of changes. Start over to keep exploring."),
    ).toBeTruthy();
  });
});
