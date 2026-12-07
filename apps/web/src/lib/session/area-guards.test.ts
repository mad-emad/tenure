import { beforeEach, describe, expect, it, vi } from "vitest";
import { navigationFor } from "@/lib/navigation";
import { areaPrefixes, type GuardedArea, mayOpenArea } from "./area-guards";
import type { Capabilities, Session } from "./session";

// 04-security.md AUTHZ-26: for each guarded route group, a session whose flag is false gets the
// not-found page, and the navigation built for it has no link into the group.

const notFoundError = new Error("NEXT_NOT_FOUND");
let current: Session | null = null;

vi.mock("server-only", () => ({}));
vi.mock("next/headers", () => ({ headers: () => Promise.resolve(new Headers()) }));
vi.mock("next/navigation", () => ({
  notFound: () => {
    throw notFoundError;
  },
  redirect: (to: string) => {
    throw new Error(`NEXT_REDIRECT ${to}`);
  },
}));
vi.mock("./get-session", () => ({
  getSession: () => Promise.resolve(current),
  readSessionState: () =>
    Promise.resolve(
      current === null ? { kind: "signed-out" } : { kind: "signed-in", session: current },
    ),
}));
vi.mock("./get-instance", () => ({
  getInstance: () =>
    Promise.resolve({ setupRequired: false, demoEnabled: false, demoLifetimeHours: 0 }),
}));

const { requireArea } = await import("./require-session");

const everything: Capabilities = {
  isAdmin: true,
  isManager: true,
  hasCompensationPermission: true,
  hasFeedbackRequests: true,
};

function sessionWith(capabilities: Capabilities): Session {
  return {
    user: {
      id: "u1",
      employeeId: "e1",
      displayName: "Maya Lindqvist",
      email: "maya@example.com",
      pictureUrl: null,
    },
    organization: {
      name: "Northwind Studio",
      logoUrl: null,
      timeZone: "Europe/Berlin",
      currency: "EUR",
      isDemo: false,
      demoEndsAt: null,
      demoPerson: null,
    },
    capabilities,
  };
}

const withoutFlag: Record<GuardedArea, Capabilities> = {
  team: { ...everything, isManager: false },
  organization: { ...everything, isAdmin: false },
  compensation: { ...everything, hasCompensationPermission: false },
};

const linksInto = (capabilities: Capabilities, prefix: string) =>
  navigationFor(capabilities)
    .flatMap((section) =>
      section.items.flatMap((item) => [item.href, ...(item.tabs ?? []).map((tab) => tab.href)]),
    )
    .filter((href) => href === prefix || href.startsWith(`${prefix}/`));

const areas: GuardedArea[] = ["team", "organization", "compensation"];

describe.each(areas)("the %s area", (area) => {
  beforeEach(() => {
    current = null;
  });

  it("answers page not found to a session without its flag", async () => {
    current = sessionWith(withoutFlag[area]);
    expect(mayOpenArea(withoutFlag[area], area)).toBe(false);
    await expect(requireArea(area)).rejects.toBe(notFoundError);
  });

  it("gives that session no link into it", () => {
    expect(linksInto(withoutFlag[area], areaPrefixes[area])).toEqual([]);
  });

  it("opens for a session with every flag", async () => {
    current = sessionWith(everything);
    await expect(requireArea(area)).resolves.toBe(current);
    expect(linksInto(everything, areaPrefixes[area]).length).toBeGreaterThan(0);
  });

  it("sends a visitor without a session to sign in", async () => {
    await expect(requireArea(area)).rejects.toThrow("NEXT_REDIRECT /sign-in?next=%2Fhome");
  });
});
