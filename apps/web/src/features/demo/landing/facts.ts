// What the landing designs may say about Tenure, in one place, so three pages tell the same true
// story (09-demo.md DEMO-72: no promise of pay runs, payroll processing, loan disbursement or
// expense settlement; those are recorded as workflow steps only). The numbers are the demo's fixed
// dataset (09-demo.md section 2.2, DEMO-08) and the people are its three demo people (section 3).

export const sourceUrl = "https://github.com/mad-emad/tenure";

/** The demo organization every visitor receives. */
export const story = {
  organization: "Northstar Labs",
  people: 40,
  companies: 2,
  departments: 6,
  shifts: 2,
  attendanceDays: 60,
  leaveRequests: 40,
  assets: 55,
  hiringCases: 5,
  announcements: 8,
  praise: 30,
} as const;

export type AreaName = "Me" | "My team" | "Organization";

/** The application's three areas and who each is for (01-product.md PROD-09). */
export const areas: readonly { name: AreaName; audience: string; holds: string }[] = [
  {
    name: "Me",
    audience: "Everyone",
    holds: "Check-in, attendance, leave, expenses, loans, documents, assets and your own pay.",
  },
  {
    name: "My team",
    audience: "Anyone with a direct report",
    holds: "Requests waiting for you, who is away, the team calendar and the team's days.",
  },
  {
    name: "Organization",
    audience: "Admins",
    holds: "People, structure, policies, shifts, compensation, hiring, exits and the audit trail.",
  },
];

export type Persona = {
  /** The person's roster number, which is also their picture's place on the sheet. */
  number: number;
  key: "contributor" | "teamLead" | "hrAdmin";
  name: string;
  firstName: string;
  title: string;
  account: "Employee" | "Admin";
  areas: readonly AreaName[];
  /** One line on where the person sits. */
  role: string;
  /** What the demo has waiting when the visitor enters as this person. */
  finds: readonly string[];
};

/** The three people a visitor can be, in the order a request travels: asks, decides, runs. */
export const personas: readonly Persona[] = [
  {
    number: 15,
    key: "contributor",
    name: "Amara Okafor",
    firstName: "Amara",
    title: "Software Engineer, Platform",
    account: "Employee",
    areas: ["Me"],
    role: "Reports to Mateo. Sees her own work life and nothing else.",
    finds: [
      "A leave request waiting for Mateo",
      "A day with a missing check-out and a correction filed",
      "A passport that expires in 21 days",
    ],
  },
  {
    number: 14,
    key: "teamLead",
    name: "Mateo Fernández",
    firstName: "Mateo",
    title: "Engineering Lead, Platform",
    account: "Employee",
    areas: ["Me", "My team"],
    role: "Four direct reports, so the My team area appears for him on its own.",
    finds: [
      "Amara's leave request and attendance correction to decide",
      "Diego's expense to approve",
      "His own conference expense, waiting for someone else",
    ],
  },
  {
    number: 2,
    key: "hrAdmin",
    name: "Lina Haddad",
    firstName: "Lina",
    title: "Head of People",
    account: "Admin",
    areas: ["Me", "My team", "Organization"],
    role: "Runs the organization, and still cannot approve her own requests.",
    finds: [
      "3 leave requests, 4 expenses and 3 documents waiting for a decision",
      "A candidate who accepted, ready for Hire",
      "A resignation to answer",
    ],
  },
];

/** Who may decide each kind of request (01-product.md section 3.5). */
export const approvals: readonly { request: string; decidedBy: string }[] = [
  { request: "Leave request", decidedBy: "Manager or an Admin" },
  { request: "Attendance correction", decidedBy: "Manager or an Admin" },
  { request: "Expense request", decidedBy: "Manager or an Admin" },
  { request: "Marking an expense paid", decidedBy: "An Admin" },
  { request: "Loan request", decidedBy: "An Admin" },
  { request: "Resignation or termination", decidedBy: "An Admin" },
  { request: "Document verification", decidedBy: "An Admin" },
];

export type ModuleGroup =
  | "People"
  | "Time"
  | "Pay and money"
  | "Records"
  | "Hiring and exits"
  | "Company";

/** What Tenure covers, in the product's own words and without overpromising. */
export const modules: readonly { group: ModuleGroup; name: string; line: string }[] = [
  {
    group: "People",
    name: "Directory and profiles",
    line: "Every person as a card, and a profile with a tab for each part of their work life.",
  },
  {
    group: "People",
    name: "Org chart",
    line: "Reporting lines drawn as a tree. The manager is derived from the line, never assigned.",
  },
  {
    group: "People",
    name: "Companies and departments",
    line: "Several legal entities, one set of departments, one place for everyone.",
  },
  {
    group: "Time",
    name: "Attendance",
    line: "Check in and out on the server's clock. Each day gets a label and its hours.",
  },
  {
    group: "Time",
    name: "Corrections",
    line: "Forgot to check out? Ask to fix the day; your manager decides.",
  },
  {
    group: "Time",
    name: "Shifts and holidays",
    line: "Working days, start and end times, and named sets of public holidays.",
  },
  {
    group: "Time",
    name: "Leave",
    line: "Policies with accrual and carry-forward, live balances, full and half days.",
  },
  {
    group: "Pay and money",
    name: "Compensation",
    line: "Salary components and a pay structure per person, behind its own permission.",
  },
  {
    group: "Pay and money",
    name: "Payslip preview",
    line: "This month's earnings, deductions and net, computed on the spot. Nothing is issued or paid.",
  },
  {
    group: "Pay and money",
    name: "Expenses",
    line: "Claims with items and receipts, tracked from Waiting to Approved to Paid.",
  },
  {
    group: "Pay and money",
    name: "Loans",
    line: "A request and its status, from Waiting to Completed. No repayment schedule.",
  },
  {
    group: "Records",
    name: "Documents",
    line: "Required types, verification, and a list of what expires in the next 30 days.",
  },
  {
    group: "Records",
    name: "Assets",
    line: "Who holds which laptop, with every hand-over kept in the asset's history.",
  },
  {
    group: "Records",
    name: "Audit trail",
    line: "Who changed what and when, before and after. Nobody edits it.",
  },
  {
    group: "Hiring and exits",
    name: "Hiring",
    line: "Candidates, tasks and offers. An accepted offer becomes a person with one click.",
  },
  {
    group: "Hiring and exits",
    name: "Exits",
    line: "Resignations and terminations, decided by an Admin, with a clean last day.",
  },
  {
    group: "Company",
    name: "Announcements",
    line: "Posts for everyone or a chosen audience, with likes, comments and mentions.",
  },
  {
    group: "Company",
    name: "Praise",
    line: "A badge and a few words for a colleague, visible to the whole company.",
  },
  {
    group: "Company",
    name: "Home and dashboards",
    line: "A home for each person, a team view for managers, a dashboard for Admins.",
  },
  {
    group: "Company",
    name: "Command search",
    line: "Ctrl K opens any page or person you are allowed to see.",
  },
];

/** What the project is made of (the repository's own manifests hold the exact versions). */
export const stack: readonly { part: string; made: string }[] = [
  { part: "API", made: "ASP.NET Core on .NET 11" },
  { part: "Web", made: "Next.js 16, React 19, TypeScript" },
  { part: "Data", made: "PostgreSQL 18" },
  { part: "Hosting", made: "Docker Compose, on your own server" },
  { part: "Licence", made: "MIT" },
];

/** How the code is kept honest: checks that exist in the repository today. */
export const craft: readonly { name: string; line: string }[] = [
  {
    name: "Rules live in the API",
    line: "The browser shows what the API allows. It never decides.",
  },
  {
    name: "One organization per row",
    line: "Every table is filtered by organization, and a test proves it.",
  },
  {
    name: "Typed end to end",
    line: "The web client is generated from the API's OpenAPI contract.",
  },
  { name: "Tested boundaries", line: "Each endpoint has a test for every permission edge." },
  {
    name: "Accessible by default",
    line: "Keyboard, focus and contrast are lint errors, not afterthoughts.",
  },
  { name: "Ready for right-to-left", line: "No class or style encodes left or right." },
];
