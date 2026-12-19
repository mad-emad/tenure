import type { StaticImageData } from "next/image";
import amaraDashboardDark from "../assets/product/amara-dashboard-dark.webp";
import amaraDashboardLight from "../assets/product/amara-dashboard-light.webp";
import amaraHiringDark from "../assets/product/amara-hiring-dark.webp";
import amaraHiringLight from "../assets/product/amara-hiring-light.webp";
import linaAttendanceDark from "../assets/product/lina-attendance-dark.webp";
import linaAttendanceLight from "../assets/product/lina-attendance-light.webp";
import linaHomeDark from "../assets/product/lina-home-dark.webp";
import linaHomeLight from "../assets/product/lina-home-light.webp";
import linaLeaveDark from "../assets/product/lina-leave-dark.webp";
import linaLeaveLight from "../assets/product/lina-leave-light.webp";
import mateoApprovalsDark from "../assets/product/mateo-approvals-dark.webp";
import mateoApprovalsLight from "../assets/product/mateo-approvals-light.webp";
import mateoTeamDark from "../assets/product/mateo-team-dark.webp";
import mateoTeamLight from "../assets/product/mateo-team-light.webp";
import orgChartDark from "../assets/product/org-chart-dark.webp";
import orgChartLight from "../assets/product/org-chart-light.webp";

// The real screens of the product (staging, 1920 x 1200, light and dark) and the parts of them this
// page looks at. A region is `[x, y, width, height]` in the picture's own pixels.
export type Region = readonly [x: number, y: number, width: number, height: number];

export type ShotName =
  | "lina-home"
  | "lina-leave"
  | "lina-attendance"
  | "mateo-approvals"
  | "mateo-team"
  | "amara-dashboard"
  | "amara-hiring"
  | "org-chart";

export type Shot = {
  light: StaticImageData;
  dark: StaticImageData;
  /** What the screen shows, for someone who cannot see it. */
  alt: string;
  /** The part a phone shows, close enough to read. */
  closeUp: Region;
};

export const shots: Record<ShotName, Shot> = {
  "lina-home": {
    light: linaHomeLight,
    dark: linaHomeDark,
    alt: "Lina's home in Tenure: today's check-in, her two waiting requests, announcements, leave balances and upcoming holidays.",
    closeUp: [352, 150, 648, 713],
  },
  "lina-leave": {
    light: linaLeaveLight,
    dark: linaLeaveDark,
    alt: "Lina's leave page: 22.5 days of annual leave available, 10 sick days, and her requests, one of them waiting.",
    closeUp: [352, 150, 648, 713],
  },
  "lina-attendance": {
    light: linaAttendanceLight,
    dark: linaAttendanceDark,
    alt: "Lina's attendance: checked out after 8 hours 15 minutes, and December day by day with the hours of each.",
    closeUp: [352, 150, 648, 713],
  },
  "mateo-approvals": {
    light: mateoApprovalsLight,
    dark: mateoApprovalsDark,
    alt: "Mateo's approvals: three requests from his team wait for his decision, two of them from Lina.",
    closeUp: [352, 150, 648, 713],
  },
  "mateo-team": {
    light: mateoTeamLight,
    dark: mateoTeamDark,
    alt: "Mateo's team: his four direct reports today, three requests waiting for him, and who is away.",
    closeUp: [352, 150, 648, 713],
  },
  "amara-dashboard": {
    light: amaraDashboardLight,
    dark: amaraDashboardDark,
    alt: "Amara's dashboard: head count, sixteen waiting decisions by kind, sign-in activity, new hires, people leaving and birthdays.",
    closeUp: [352, 150, 648, 713],
  },
  "amara-hiring": {
    light: amaraHiringLight,
    dark: amaraHiringDark,
    alt: "Hiring: five candidates with their stage, from offer released to hired.",
    closeUp: [352, 150, 648, 713],
  },
  "org-chart": {
    light: orgChartLight,
    dark: orgChartDark,
    alt: "The org chart: Northstar Labs, its chief executive and the reporting lines below her.",
    closeUp: [880, 380, 648, 713],
  },
};
