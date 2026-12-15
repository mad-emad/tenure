import { describe, expect, it } from "vitest";
import { locate, meets, navigationFor, sidebarFor } from "./navigation";
import type { Capabilities } from "./session/session";

const employee: Capabilities = {
  isAdmin: false,
  isManager: false,
  hasCompensationPermission: false,
  hasFeedbackRequests: false,
};
const manager: Capabilities = { ...employee, isManager: true };
const admin: Capabilities = { ...employee, isAdmin: true };
const payrollAdmin: Capabilities = { ...admin, hasCompensationPermission: true };

const labels = (capabilities: Capabilities) =>
  navigationFor(capabilities).map((section) => section.label);
const hrefs = (capabilities: Capabilities) =>
  navigationFor(capabilities).flatMap((section) =>
    section.items.flatMap((item) => [item.href, ...(item.tabs ?? []).map((entry) => entry.href)]),
  );

describe("navigationFor (01-product.md PROD-33, PROD-34)", () => {
  it("shows an employee only Me and Company", () => {
    expect(labels(employee)).toEqual(["Me", "Company"]);
  });

  it("adds My team for a manager", () => {
    expect(labels(manager)).toEqual(["Me", "Company", "My team"]);
  });

  it("adds Organization for an Admin", () => {
    expect(labels(admin)).toEqual(["Me", "Company", "Organization"]);
  });

  it("shows Compensation only with the compensation permission", () => {
    expect(hrefs(admin)).not.toContain("/admin/compensation");
    expect(hrefs(payrollAdmin)).toContain("/admin/compensation");
    expect(hrefs(payrollAdmin)).toContain("/admin/compensation/components");
  });

  it("shows Feedback requests only to a feedback provider", () => {
    expect(hrefs(employee)).not.toContain("/feedback-requests");
    expect(hrefs({ ...employee, hasFeedbackRequests: true })).toContain("/feedback-requests");
  });

  it("never needs more than the session says", () => {
    expect(meets(employee, "signedIn")).toBe(true);
    expect(meets({ ...employee, hasCompensationPermission: true }, "compensation")).toBe(false);
  });
});

describe("locate", () => {
  const sections = navigationFor(payrollAdmin);

  it("finds an entry and its tab", () => {
    const location = locate("/admin/leave/policies", sections);
    expect(location?.item.label).toBe("Leave");
    expect(location?.tab?.label).toBe("Policies");
  });

  it("finds a list entry for a record page", () => {
    expect(locate("/admin/leave/policies/9/edit", sections)?.tab?.label).toBe("Policies");
    expect(locate("/leave/requests/9", sections)?.item.label).toBe("My leave");
  });

  it("prefers the longest match", () => {
    expect(locate("/admin/compensation/components", sections)?.tab?.label).toBe(
      "Salary components",
    );
  });

  it("does not match a longer word", () => {
    expect(locate("/leaves", sections)).toBeNull();
  });

  it("finds nothing for a page outside the navigation", () => {
    expect(locate("/settings", sections)).toBeNull();
  });
});

const rows = (capabilities: Capabilities) =>
  sidebarFor(navigationFor(capabilities)).map((area) => ({
    label: area.label,
    rows: area.entries.map((entry) =>
      entry.kind === "item" ? entry.item.label : `${entry.folder.label}/${entry.items.length}`,
    ),
  }));

describe("sidebarFor", () => {
  it("keeps Home alone and gathers each folder's entries under it", () => {
    expect(rows(manager)).toEqual([
      { label: null, rows: ["Home", "My HR/7", "Company/5", "My team/4"] },
    ]);
  });

  it("heads only the Administration area", () => {
    expect(rows(payrollAdmin).map((area) => area.label)).toEqual([null, "Administration"]);
    expect(rows(payrollAdmin)[1]?.rows).toEqual([
      "Dashboard",
      "Workforce/3",
      "Time and leave/4",
      "Pay and expenses/3",
      "Organization/2",
      "Records/2",
      "Audit trail",
      "Settings",
    ]);
  });
});
