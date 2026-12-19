import type { Route } from "next";
import type { Session } from "@/lib/session/session";

// The one place a path string is written (05-architecture.md §6.8), complete from the route
// table of §6.2. Links, redirects, the sidebar, command search, tabs and breadcrumbs read it.
// A path built at run time; the route-table test (WEB-37) proves every pattern has a page.
// oxlint-disable-next-line typescript/no-unsafe-type-assertion -- typed routes cannot see a path assembled from an id
const asRoute = (value: string): Route => value as Route;
const withId =
  (prefix: string, suffix = "") =>
  (id: string): Route =>
    asRoute(`${prefix}/${id}${suffix}`);

export const routes = {
  landing: "/",
  demo: "/demo",
  demoEnded: "/demo/ended",
  signIn: "/sign-in",
  forgotPassword: "/forgot-password", // gitleaks:allow -- a path, not a password
  resetPassword: "/reset-password", // gitleaks:allow -- a path, not a password
  activate: "/activate",
  setup: "/setup",
  // The landing designs being compared; the chosen one becomes `/` and this goes.
  landingDesign: withId("/landing"),

  home: "/home",
  attendance: "/attendance",
  attendanceCorrection: withId("/attendance/corrections"),
  leave: "/leave",
  leaveRequest: withId("/leave/requests"),
  expenses: "/expenses",
  expenseNew: "/expenses/new",
  expense: withId("/expenses"),
  pay: "/pay",
  loans: "/loans",
  loan: withId("/loans"),
  assets: "/assets",
  documents: "/documents",
  document: withId("/documents"),
  exit: "/exit",
  feedbackRequests: "/feedback-requests",
  people: "/people",
  person: withId("/people"),
  orgChart: "/org-chart",
  about: "/about",
  announcements: "/announcements",
  announcement: withId("/announcements"),
  praise: "/praise",
  notifications: "/notifications",
  settings: "/settings",

  team: {
    overview: "/team",
    approvals: "/team/approvals",
    calendar: "/team/calendar",
    attendance: "/team/attendance",
  },

  admin: {
    dashboard: "/admin/dashboard",
    employees: "/admin/employees",
    employeeNew: "/admin/employees/new",
    employeeImport: "/admin/employees/import",
    companies: "/admin/companies",
    companyNew: "/admin/companies/new",
    company: withId("/admin/companies"),
    companyEdit: withId("/admin/companies", "/edit"),
    departments: "/admin/departments",
    settings: "/admin/settings",
    attendance: "/admin/attendance",
    attendanceCorrections: "/admin/attendance/corrections",
    shifts: "/admin/shifts",
    shiftNew: "/admin/shifts/new",
    shiftEdit: withId("/admin/shifts", "/edit"),
    holidays: "/admin/holidays",
    leave: "/admin/leave",
    leavePolicies: "/admin/leave/policies",
    leavePolicyNew: "/admin/leave/policies/new",
    leavePolicyEdit: withId("/admin/leave/policies", "/edit"),
    leaveBalances: "/admin/leave/balances",
    compensation: "/admin/compensation",
    compensationComponents: "/admin/compensation/components",
    loans: "/admin/loans",
    expenses: "/admin/expenses",
    expenseCategories: "/admin/expenses/categories",
    expenseSummary: "/admin/expenses/summary",
    assets: "/admin/assets",
    asset: withId("/admin/assets"),
    assetCategories: "/admin/assets/categories",
    documents: "/admin/documents",
    documentTypes: "/admin/documents/types",
    documentsOrganization: "/admin/documents/organization",
    hiring: "/admin/hiring",
    candidate: withId("/admin/hiring"),
    exits: "/admin/exits",
    exit: withId("/admin/exits"),
    activity: "/admin/activity",
  },
} as const;

/** A person's home: the Admin dashboard for an Admin, the employee home otherwise (PROD-37). */
export function homeFor(session: Pick<Session, "capabilities">): Route {
  return session.capabilities.isAdmin ? routes.admin.dashboard : routes.home;
}

/** A `next` parameter is honoured only when it is a path inside the application (WEB-05). */
export function safeNext(next: string | null | undefined): Route | null {
  if (
    typeof next !== "string" ||
    !next.startsWith("/") ||
    next.startsWith("//") ||
    next.includes("\\")
  ) {
    return null;
  }
  return asRoute(next);
}

/** The sign-in page, remembering where the person was going. */
export function signInWithNext(next: string): Route {
  return asRoute(`${routes.signIn}?next=${encodeURIComponent(next)}`);
}

/**
 * The notification kinds of 02-rules/notifications.md. Interim: WP-03 adds the kind enum to the
 * contract; the integrator then types this from the generated enum (WP-02 report, gap G-02).
 */
export type NotificationKind =
  | "LeaveSubmitted"
  | "LeaveDecided"
  | "LeaveCancelled"
  | "CorrectionSubmitted"
  | "CorrectionDecided"
  | "ShiftAssigned"
  | "ExpenseSubmitted"
  | "ExpenseDecided"
  | "ExpensePaid"
  | "LoanSubmitted"
  | "LoanDecided"
  | "LoanPaidOut"
  | "DocumentSubmitted"
  | "DocumentDecided"
  | "AssetAssigned"
  | "ExitSubmitted"
  | "ExitDecided"
  | "CandidateTaskAssigned"
  | "AnnouncementPosted"
  | "MentionedInAnnouncement"
  | "MentionedInComment"
  | "PraiseReceived";

export type NotificationTarget = {
  kind: NotificationKind;
  entityType: string;
  entityId: string;
  /** The recipient's own employee id, for targets that open their own profile. */
  selfEmployeeId: string;
  /** For ExitDecided: a resignation's leaver follows it on My resignation (02-rules/exits.md). */
  exitKind?: "resignation" | "termination";
};

type TargetRoute = (target: NotificationTarget) => Route;

const byId =
  (route: (id: string) => Route): TargetRoute =>
  (target) =>
    route(target.entityId);

/** One entry per kind; a kind without a page fails the type check (NTF-03, WEB-36). */
const notificationRoutes: Record<NotificationKind, TargetRoute> = {
  LeaveSubmitted: byId(routes.leaveRequest),
  LeaveDecided: byId(routes.leaveRequest),
  LeaveCancelled: byId(routes.leaveRequest),
  CorrectionSubmitted: byId(routes.attendanceCorrection),
  CorrectionDecided: byId(routes.attendanceCorrection),
  ShiftAssigned: () => routes.attendance,
  ExpenseSubmitted: byId(routes.expense),
  ExpenseDecided: byId(routes.expense),
  ExpensePaid: byId(routes.expense),
  LoanSubmitted: byId(routes.loan),
  LoanDecided: byId(routes.loan),
  LoanPaidOut: byId(routes.loan),
  DocumentSubmitted: byId(routes.document),
  DocumentDecided: byId(routes.document),
  AssetAssigned: () => routes.assets,
  ExitSubmitted: byId(routes.admin.exit),
  ExitDecided: (target) =>
    target.exitKind === "resignation" ? routes.exit : routes.admin.exit(target.entityId),
  CandidateTaskAssigned: () => routes.feedbackRequests,
  AnnouncementPosted: byId(routes.announcement),
  MentionedInAnnouncement: byId(routes.announcement),
  MentionedInComment: (target) =>
    target.entityType === "Company"
      ? routes.admin.company(target.entityId)
      : routes.person(target.entityId),
  PraiseReceived: (target) => routes.person(target.selfEmployeeId),
};

/** The canonical page a notification opens (05-architecture.md WEB-36). */
export function notificationHref(target: NotificationTarget): Route {
  return notificationRoutes[target.kind](target);
}
