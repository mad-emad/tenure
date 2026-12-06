import type { Route } from "next";
import {
  BadgeDollarSignIcon,
  BriefcaseBusinessIcon,
  Building2Icon,
  CalendarCheckIcon,
  CalendarDaysIcon,
  CalendarRangeIcon,
  CheckCheckIcon,
  ClipboardListIcon,
  ClockIcon,
  FileTextIcon,
  HandCoinsIcon,
  HeartHandshakeIcon,
  HomeIcon,
  InfoIcon,
  LaptopIcon,
  LayoutDashboardIcon,
  LogOutIcon,
  type LucideIcon,
  MegaphoneIcon,
  MessageSquareMoreIcon,
  NetworkIcon,
  ReceiptIcon,
  ScrollTextIcon,
  SettingsIcon,
  SparklesIcon,
  SunIcon,
  UserPlusIcon,
  UsersIcon,
  WalletIcon,
} from "lucide-react";
import { routes } from "@/lib/routes";
import type { Capabilities } from "@/lib/session/session";

// The navigation registry (05-architecture.md §6.8, 01-product.md section 5): every sidebar
// entry, its icon, its area and what it requires. Sidebar, command search, tabs and breadcrumbs
// read it; nothing else lists pages (PROD-31).

/** What a navigation entry needs from the session (05-architecture.md §6.8, PROD-34). */
export type NavRequirement = "signedIn" | "manager" | "admin" | "compensation" | "feedbackProvider";

/** A sibling page shown as a tab of its entry (`RouteTabs`, 10-interface.md section 5). */
export type NavTab = { label: string; href: Route; requires: NavRequirement };

export type NavItem = {
  label: string;
  href: Route;
  icon: LucideIcon;
  requires: NavRequirement;
  tabs?: NavTab[];
};

export type NavArea = "me" | "team" | "organization";
export type NavSection = { area: NavArea; label: string; items: NavItem[] };

const tab = (label: string, href: Route, requires: NavRequirement = "admin"): NavTab => ({
  label,
  href,
  requires,
});

/** The sidebar groups of 01-product.md section 5.2, in its order. */
export const navigation: NavSection[] = [
  {
    area: "me",
    label: "Me",
    items: [
      { label: "Home", href: routes.home, icon: HomeIcon, requires: "signedIn" },
      { label: "My attendance", href: routes.attendance, icon: ClockIcon, requires: "signedIn" },
      { label: "My leave", href: routes.leave, icon: CalendarDaysIcon, requires: "signedIn" },
      { label: "My expenses", href: routes.expenses, icon: ReceiptIcon, requires: "signedIn" },
      { label: "My loans", href: routes.loans, icon: HandCoinsIcon, requires: "signedIn" },
      { label: "My pay", href: routes.pay, icon: WalletIcon, requires: "signedIn" },
      { label: "My assets", href: routes.assets, icon: LaptopIcon, requires: "signedIn" },
      { label: "Documents", href: routes.documents, icon: FileTextIcon, requires: "signedIn" },
      {
        label: "Feedback requests",
        href: routes.feedbackRequests,
        icon: MessageSquareMoreIcon,
        requires: "feedbackProvider",
      },
    ],
  },
  {
    area: "me",
    label: "Company",
    items: [
      {
        label: "Announcements",
        href: routes.announcements,
        icon: MegaphoneIcon,
        requires: "signedIn",
      },
      { label: "Praise", href: routes.praise, icon: SparklesIcon, requires: "signedIn" },
      { label: "Directory", href: routes.people, icon: UsersIcon, requires: "signedIn" },
      { label: "Org chart", href: routes.orgChart, icon: NetworkIcon, requires: "signedIn" },
      { label: "About", href: routes.about, icon: InfoIcon, requires: "signedIn" },
    ],
  },
  {
    area: "team",
    label: "My team",
    items: [
      { label: "Team", href: routes.team.overview, icon: HeartHandshakeIcon, requires: "manager" },
      {
        label: "Approvals",
        href: routes.team.approvals,
        icon: CheckCheckIcon,
        requires: "manager",
      },
      {
        label: "Team calendar",
        href: routes.team.calendar,
        icon: CalendarRangeIcon,
        requires: "manager",
      },
      {
        label: "Team attendance",
        href: routes.team.attendance,
        icon: CalendarCheckIcon,
        requires: "manager",
      },
    ],
  },
  {
    area: "organization",
    label: "Organization",
    items: [
      {
        label: "Dashboard",
        href: routes.admin.dashboard,
        icon: LayoutDashboardIcon,
        requires: "admin",
      },
      { label: "People", href: routes.admin.employees, icon: UserPlusIcon, requires: "admin" },
      { label: "Companies", href: routes.admin.companies, icon: Building2Icon, requires: "admin" },
      {
        label: "Departments",
        href: routes.admin.departments,
        icon: BriefcaseBusinessIcon,
        requires: "admin",
      },
      {
        label: "Attendance",
        href: routes.admin.attendance,
        icon: ClockIcon,
        requires: "admin",
        tabs: [
          tab("Attendance", routes.admin.attendance),
          tab("Corrections", routes.admin.attendanceCorrections),
        ],
      },
      { label: "Shifts", href: routes.admin.shifts, icon: CalendarCheckIcon, requires: "admin" },
      { label: "Holidays", href: routes.admin.holidays, icon: SunIcon, requires: "admin" },
      {
        label: "Leave",
        href: routes.admin.leave,
        icon: CalendarDaysIcon,
        requires: "admin",
        tabs: [
          tab("Requests", routes.admin.leave),
          tab("Policies", routes.admin.leavePolicies),
          tab("Balances", routes.admin.leaveBalances),
        ],
      },
      {
        label: "Compensation",
        href: routes.admin.compensation,
        icon: BadgeDollarSignIcon,
        requires: "compensation",
        tabs: [
          tab("Pay structures", routes.admin.compensation, "compensation"),
          tab("Salary components", routes.admin.compensationComponents, "compensation"),
        ],
      },
      { label: "Loans", href: routes.admin.loans, icon: HandCoinsIcon, requires: "admin" },
      {
        label: "Expenses",
        href: routes.admin.expenses,
        icon: ReceiptIcon,
        requires: "admin",
        tabs: [
          tab("Requests", routes.admin.expenses),
          tab("Summary", routes.admin.expenseSummary),
          tab("Categories", routes.admin.expenseCategories),
        ],
      },
      {
        label: "Assets",
        href: routes.admin.assets,
        icon: LaptopIcon,
        requires: "admin",
        tabs: [
          tab("Assets", routes.admin.assets),
          tab("Categories and types", routes.admin.assetCategories),
        ],
      },
      {
        label: "Documents",
        href: routes.admin.documents,
        icon: FileTextIcon,
        requires: "admin",
        tabs: [
          tab("Employee documents", routes.admin.documents),
          tab("Document types", routes.admin.documentTypes),
          tab("Organization documents", routes.admin.documentsOrganization),
        ],
      },
      { label: "Hiring", href: routes.admin.hiring, icon: ClipboardListIcon, requires: "admin" },
      { label: "Exits", href: routes.admin.exits, icon: LogOutIcon, requires: "admin" },
      {
        label: "Audit trail",
        href: routes.admin.activity,
        icon: ScrollTextIcon,
        requires: "admin",
      },
      { label: "Settings", href: routes.admin.settings, icon: SettingsIcon, requires: "admin" },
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
