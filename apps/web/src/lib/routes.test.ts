import { existsSync, readdirSync } from "node:fs";
import { join, relative, sep } from "node:path";
import { describe, expect, it } from "vitest";
import { navigation } from "./navigation";
import {
  homeFor,
  type NotificationKind,
  notificationHref,
  routes,
  safeNext,
  signInWithNext,
} from "./routes";

const appDir = join(import.meta.dirname, "..", "app");

// Every `page.tsx` under `src/app` as its URL pattern; route groups add no segment.
function pagePatterns(dir: string): string[] {
  return readdirSync(dir, { withFileTypes: true }).flatMap((entry) => {
    const path = join(dir, entry.name);
    if (entry.isDirectory()) {
      return pagePatterns(path);
    }
    if (entry.name !== "page.tsx") {
      return [];
    }
    const segments = relative(appDir, dir)
      .split(sep)
      .filter((segment) => segment !== "" && !segment.startsWith("("));
    return [`/${segments.join("/")}`];
  });
}

// Every entry of `routes`: a path, or a path builder called with the `[id]` placeholder.
type RouteTree = string | ((id: string) => string) | { [key: string]: RouteTree };

function routeEntries(value: RouteTree): string[] {
  if (typeof value === "string") {
    return [value];
  }
  if (typeof value === "function") {
    return [value("[id]")];
  }
  return Object.values(value).flatMap(routeEntries);
}

const pages = new Set(pagePatterns(appDir));
const signedInPages = new Set(pagePatterns(join(appDir, "(app)")));
const entries = new Set(routeEntries(routes));

describe("the route table (05-architecture.md WEB-37)", () => {
  it("has a page for every entry", () => {
    expect([...entries].filter((entry) => !pages.has(entry))).toEqual([]);
  });

  it("has an entry for every signed-in page", () => {
    expect([...signedInPages].filter((page) => !entries.has(page))).toEqual([]);
  });

  it("has an entry for every page outside the component gallery", () => {
    const gallery = "/components";
    expect([...pages].filter((page) => page !== gallery && !entries.has(page))).toEqual([]);
  });

  it("points every navigation item and tab at an entry", () => {
    const targets = navigation.flatMap((section) =>
      section.items.flatMap((item) => [item.href, ...(item.tabs ?? []).map((entry) => entry.href)]),
    );
    expect(targets.filter((target) => !entries.has(target))).toEqual([]);
  });
});

// Every folder under `dir`, `dir` included.
function folders(dir: string): string[] {
  return [
    dir,
    ...readdirSync(dir, { withFileTypes: true })
      .filter((entry) => entry.isDirectory())
      .flatMap((entry) => folders(join(dir, entry.name))),
  ];
}

const signedInDir = join(appDir, "(app)");
const signedInFolders = folders(signedInDir);
const holding = (file: string) =>
  signedInFolders.filter((folder) => existsSync(join(folder, file)));
const inside = (folder: string, parent: string) => folder.startsWith(parent + sep);

// A `loading.tsx` wraps its folder's children in a Suspense boundary, and a layout rendered inside
// one streams after the 200 status is sent, so a guard's notFound() there could no longer answer
// 404 (WEB-02, WEB-39, WEB-40).
describe("the loading boundaries (05-architecture.md WEB-40)", () => {
  const boundaries = holding("loading.tsx");

  it("puts no layout inside a loading boundary", () => {
    const wrapped = holding("layout.tsx").filter((layout) =>
      boundaries.some((boundary) => inside(layout, boundary)),
    );
    expect(wrapped.map((folder) => relative(appDir, folder))).toEqual([]);
  });

  it("covers every signed-in page with a loading boundary", () => {
    const uncovered = holding("page.tsx").filter(
      (page) => !boundaries.some((boundary) => page === boundary || inside(page, boundary)),
    );
    expect(uncovered.map((folder) => relative(appDir, folder))).toEqual([]);
  });

  it("would catch a boundary above a guard", () => {
    const above = [signedInDir, join(signedInDir, "admin")];
    for (const boundary of above) {
      expect(holding("layout.tsx").some((layout) => inside(layout, boundary))).toBe(true);
    }
  });
});

describe("homeFor (PROD-37)", () => {
  const capabilities = {
    isManager: false,
    hasCompensationPermission: false,
    hasFeedbackRequests: false,
  };

  it("sends an Admin to the dashboard and everyone else home", () => {
    expect(homeFor({ capabilities: { ...capabilities, isAdmin: true } })).toBe("/admin/dashboard");
    expect(homeFor({ capabilities: { ...capabilities, isAdmin: false } })).toBe("/home");
  });
});

describe("safeNext (WEB-05)", () => {
  it.each(["/leave", "/people/1?tab=job"])("keeps the application path %s", (next) => {
    expect(safeNext(next)).toBe(next);
  });

  it.each([
    "https://example.com",
    "//example.com",
    String.raw`/\example.com`,
    "leave",
    "",
    null,
    undefined,
  ])("refuses %s", (next) => {
    expect(safeNext(next)).toBeNull();
  });

  it("encodes the path into the sign-in link", () => {
    expect(signInWithNext("/leave?status=approved")).toBe(
      "/sign-in?next=%2Fleave%3Fstatus%3Dapproved",
    );
  });
});

describe("notificationHref (WEB-36)", () => {
  const base = { entityType: "Any", entityId: "42", selfEmployeeId: "7" };
  const expected: Record<NotificationKind, string> = {
    LeaveSubmitted: "/leave/requests/42",
    LeaveDecided: "/leave/requests/42",
    LeaveCancelled: "/leave/requests/42",
    CorrectionSubmitted: "/attendance/corrections/42",
    CorrectionDecided: "/attendance/corrections/42",
    ShiftAssigned: "/attendance",
    ExpenseSubmitted: "/expenses/42",
    ExpenseDecided: "/expenses/42",
    ExpensePaid: "/expenses/42",
    LoanSubmitted: "/loans/42",
    LoanDecided: "/loans/42",
    LoanPaidOut: "/loans/42",
    DocumentSubmitted: "/documents/42",
    DocumentDecided: "/documents/42",
    AssetAssigned: "/assets",
    ExitSubmitted: "/admin/exits/42",
    ExitDecided: "/admin/exits/42",
    CandidateTaskAssigned: "/feedback-requests",
    AnnouncementPosted: "/announcements/42",
    MentionedInAnnouncement: "/announcements/42",
    MentionedInComment: "/people/42",
    PraiseReceived: "/people/7",
  };

  const isKind = (key: string): key is NotificationKind => key in expected;
  const kinds = Object.keys(expected).filter(isKind);

  it.each(kinds)("opens %s on its canonical page", (kind) => {
    expect(notificationHref({ ...base, kind })).toBe(expected[kind]);
  });

  it("opens a decided resignation on My resignation", () => {
    expect(notificationHref({ ...base, kind: "ExitDecided", exitKind: "resignation" })).toBe(
      "/exit",
    );
  });

  it("opens a comment on a company on that company", () => {
    expect(notificationHref({ ...base, kind: "MentionedInComment", entityType: "Company" })).toBe(
      "/admin/companies/42",
    );
  });

  it("opens every target on a page that exists", () => {
    for (const kind of kinds) {
      const href = notificationHref({ ...base, kind }).split("?")[0] ?? "";
      expect(pages.has(href.replace(/\/42(?=\/|$)/, "/[id]").replace(/\/7(?=\/|$)/, "/[id]"))).toBe(
        true,
      );
    }
  });
});
