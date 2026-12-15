import type { Route } from "next";
import { icon, type NavIcon } from "@/lib/nav-icons";
import { routes } from "@/lib/routes";
import type { Capabilities } from "@/lib/session/session";

// The navigation registry (05-architecture.md §6.8, 01-product.md section 5): every sidebar
// entry, its icon, its area and what it requires. Sidebar, command search and tabs read it;
// nothing else lists pages (PROD-31).

/** What a navigation entry needs from the session (05-architecture.md §6.8, PROD-34). */
export type NavRequirement = "signedIn" | "manager" | "admin" | "compensation" | "feedbackProvider";

/** A sibling page shown as a tab of its entry (`RouteTabs`, 10-interface.md section 5). */
type NavTab = { label: string; href: Route; requires: NavRequirement };

/** A collapsible sidebar group: its entries are listed under it, without icons. */
export type { NavIcon };

type NavFolder = { label: string; icon: NavIcon };

type NavItem = {
  label: string;
  /** The label inside its sidebar folder, where the folder already says "my" or "team". */
  short?: string;
  href: Route;
  icon: NavIcon;
  requires: NavRequirement;
  /** The sidebar folder the entry sits in; an entry without one stands on its own. */
  folder?: NavFolder;
  tabs?: NavTab[];
};

type NavArea = "me" | "team" | "organization";
export type NavSection = { area: NavArea; label: string; items: NavItem[] };

const tab = (label: string, href: Route, requires: NavRequirement = "admin"): NavTab => ({
  label,
  href,
  requires,
});

const folders = {
  me: { label: "My HR", icon: icon.user },
  company: { label: "Company", icon: icon.buildings },
  team: { label: "My team", icon: icon.team },
  workforce: { label: "Workforce", icon: icon.people },
  time: { label: "Time and leave", icon: icon.time },
  money: { label: "Pay and expenses", icon: icon.money },
  structure: { label: "Organization", icon: icon.structure },
  records: { label: "Records", icon: icon.records },
} satisfies Record<string, NavFolder>;

type Entry = Omit<NavItem, "folder">;
const page = (label: string, href: Route, pageIcon: NavIcon, requires: NavRequirement): Entry => ({
  label,
  href,
  icon: pageIcon,
  requires,
});
/** Puts entries in a sidebar folder; they stay together in the registry order. */
const inFolder = (folder: NavFolder, entries: Entry[]): NavItem[] =>
  entries.map((entry) => ({ ...entry, folder }));

/** The sidebar groups of 01-product.md section 5.2, in its order. */
export const navigation: NavSection[] = [
  {
    area: "me",
    label: "Me",
    items: [
      page("Home", routes.home, icon.home, "signedIn"),
      ...inFolder(folders.me, [
        {
          ...page("My attendance", routes.attendance, icon.clock, "signedIn"),
          short: "Attendance",
        },
        { ...page("My leave", routes.leave, icon.calendar, "signedIn"), short: "Leave" },
        { ...page("My expenses", routes.expenses, icon.bill, "signedIn"), short: "Expenses" },
        { ...page("My loans", routes.loans, icon.handMoney, "signedIn"), short: "Loans" },
        { ...page("My pay", routes.pay, icon.wallet, "signedIn"), short: "Pay" },
        { ...page("My assets", routes.assets, icon.laptop, "signedIn"), short: "Assets" },
        page("Documents", routes.documents, icon.document, "signedIn"),
        page("Feedback requests", routes.feedbackRequests, icon.chat, "feedbackProvider"),
      ]),
    ],
  },
  {
    area: "me",
    label: "Company",
    items: inFolder(folders.company, [
      page("Announcements", routes.announcements, icon.megaphone, "signedIn"),
      page("Praise", routes.praise, icon.stars, "signedIn"),
      page("Directory", routes.people, icon.userId, "signedIn"),
      page("Org chart", routes.orgChart, icon.structure, "signedIn"),
      page("About", routes.about, icon.info, "signedIn"),
    ]),
  },
  {
    area: "team",
    label: "My team",
    items: inFolder(folders.team, [
      { ...page("Team", routes.team.overview, icon.team, "manager"), short: "Overview" },
      page("Approvals", routes.team.approvals, icon.checklist, "manager"),
      {
        ...page("Team calendar", routes.team.calendar, icon.calendarDate, "manager"),
        short: "Calendar",
      },
      {
        ...page("Team attendance", routes.team.attendance, icon.calendarCheck, "manager"),
        short: "Attendance",
      },
    ]),
  },
  {
    area: "organization",
    label: "Organization",
    items: [
      page("Dashboard", routes.admin.dashboard, icon.dashboard, "admin"),
      ...inFolder(folders.workforce, [
        page("Employees", routes.admin.employees, icon.people, "admin"),
        page("Hiring", routes.admin.hiring, icon.userPlus, "admin"),
        page("Exits", routes.admin.exits, icon.logout, "admin"),
      ]),
      ...inFolder(folders.time, [
        {
          ...page("Attendance", routes.admin.attendance, icon.clock, "admin"),
          tabs: [
            tab("Attendance", routes.admin.attendance),
            tab("Corrections", routes.admin.attendanceCorrections),
          ],
        },
        page("Shifts", routes.admin.shifts, icon.calendarCheck, "admin"),
        page("Holidays", routes.admin.holidays, icon.sun, "admin"),
        {
          ...page("Leave", routes.admin.leave, icon.calendar, "admin"),
          tabs: [
            tab("Requests", routes.admin.leave),
            tab("Policies", routes.admin.leavePolicies),
            tab("Balances", routes.admin.leaveBalances),
          ],
        },
      ]),
      ...inFolder(folders.money, [
        {
          ...page("Compensation", routes.admin.compensation, icon.dollar, "compensation"),
          tabs: [
            tab("Pay structures", routes.admin.compensation, "compensation"),
            tab("Salary components", routes.admin.compensationComponents, "compensation"),
          ],
        },
        page("Loans", routes.admin.loans, icon.handMoney, "admin"),
        {
          ...page("Expenses", routes.admin.expenses, icon.bill, "admin"),
          tabs: [
            tab("Requests", routes.admin.expenses),
            tab("Summary", routes.admin.expenseSummary),
            tab("Categories", routes.admin.expenseCategories),
          ],
        },
      ]),
      ...inFolder(folders.structure, [
        page("Companies", routes.admin.companies, icon.company, "admin"),
        page("Departments", routes.admin.departments, icon.case, "admin"),
      ]),
      ...inFolder(folders.records, [
        {
          ...page("Assets", routes.admin.assets, icon.laptop, "admin"),
          tabs: [
            tab("Assets", routes.admin.assets),
            tab("Categories and types", routes.admin.assetCategories),
          ],
        },
        {
          ...page("Documents", routes.admin.documents, icon.document, "admin"),
          tabs: [
            tab("Employee documents", routes.admin.documents),
            tab("Document types", routes.admin.documentTypes),
            tab("Organization documents", routes.admin.documentsOrganization),
          ],
        },
      ]),
      page("Audit trail", routes.admin.activity, icon.audit, "admin"),
      page("Settings", routes.admin.settings, icon.settings, "admin"),
    ],
  },
];

/** Whether the session meets a requirement; the same flags the area guards read (UI-50). */
const requirementChecks: Record<NavRequirement, (capabilities: Capabilities) => boolean> = {
  signedIn: () => true,
  manager: (capabilities) => capabilities.isManager,
  admin: (capabilities) => capabilities.isAdmin,
  compensation: (capabilities) => capabilities.isAdmin && capabilities.hasCompensationPermission,
  feedbackProvider: (capabilities) => capabilities.hasFeedbackRequests,
};

export function meets(capabilities: Capabilities, requires: NavRequirement): boolean {
  return requirementChecks[requires](capabilities);
}

/** The navigation one person sees: items they may open, groups without items left out (PROD-33). */
export function navigationFor(capabilities: Capabilities): NavSection[] {
  return navigation
    .map((section) => ({
      ...section,
      items: section.items
        .filter((item) => meets(capabilities, item.requires))
        .map((item) => ({
          ...item,
          tabs: item.tabs?.filter((entry) => meets(capabilities, entry.requires)),
        })),
    }))
    .filter((section) => section.items.length > 0);
}

/** Where a path sits in the navigation: its group, its entry and, when it is one, its tab. */
export type NavLocation = { section: NavSection; item: NavItem; tab: NavTab | null };

const matches = (pathname: string, href: string) =>
  pathname === href || pathname.startsWith(`${href}/`);

/**
 * The entry whose path is the longest prefix of `pathname`, for the active sidebar entry and the
 * breadcrumbs. A record page (`/leave/requests/1`) belongs to its list's entry (`/leave`).
 */
export function locate(pathname: string, sections: NavSection[]): NavLocation | null {
  let best: NavLocation | null = null;
  let bestLength = -1;
  for (const section of sections) {
    for (const item of section.items) {
      for (const candidate of [
        { href: item.href, tab: null },
        ...(item.tabs ?? []).map((entry) => ({ href: entry.href, tab: entry })),
      ]) {
        if (matches(pathname, candidate.href) && candidate.href.length > bestLength) {
          best = { section, item, tab: candidate.tab };
          bestLength = candidate.href.length;
        }
      }
    }
  }
  return best;
}

/** One sidebar row: an entry on its own, or a folder with the entries listed under it. */
export type SidebarEntry =
  | { kind: "item"; item: NavItem }
  | { kind: "folder"; folder: NavFolder; items: NavItem[] };

/**
 * The sidebar of one person: per area, its rows in registry order, with the entries of one
 * folder gathered under it. Only the Administration area keeps a heading.
 */
export function sidebarFor(
  sections: NavSection[],
): { label: string | null; entries: SidebarEntry[] }[] {
  const areas: { label: string | null; entries: SidebarEntry[] }[] = [];
  for (const section of sections) {
    const label = section.area === "organization" ? "Administration" : null;
    let area = areas.at(-1);
    if (area === undefined || area.label !== label) {
      area = { label, entries: [] };
      areas.push(area);
    }
    for (const item of section.items) {
      const last = area.entries.at(-1);
      if (item.folder === undefined) {
        area.entries.push({ kind: "item", item });
      } else if (last?.kind === "folder" && last.folder === item.folder) {
        last.items.push(item);
      } else {
        area.entries.push({ kind: "folder", folder: item.folder, items: [item] });
      }
    }
  }
  return areas;
}
