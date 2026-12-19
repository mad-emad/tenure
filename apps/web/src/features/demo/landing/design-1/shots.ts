import type { StaticImageData } from "next/image";
import linaDashboardDark from "../assets/product/lina-dashboard-dark.webp";
import linaDashboardLight from "../assets/product/lina-dashboard-light.webp";
import linaHiringDark from "../assets/product/lina-hiring-dark.webp";
import linaHiringLight from "../assets/product/lina-hiring-light.webp";
import amaraAttendanceDark from "../assets/product/amara-attendance-dark.webp";
import amaraAttendanceLight from "../assets/product/amara-attendance-light.webp";
import amaraHomeDark from "../assets/product/amara-home-dark.webp";
import amaraHomeLight from "../assets/product/amara-home-light.webp";
import amaraLeaveDark from "../assets/product/amara-leave-dark.webp";
import amaraLeaveLight from "../assets/product/amara-leave-light.webp";
import mateoApprovalsDark from "../assets/product/mateo-approvals-dark.webp";
import mateoApprovalsLight from "../assets/product/mateo-approvals-light.webp";
import mateoTeamDark from "../assets/product/mateo-team-dark.webp";
import mateoTeamLight from "../assets/product/mateo-team-light.webp";
import orgChartDark from "../assets/product/org-chart-dark.webp";
import orgChartLight from "../assets/product/org-chart-light.webp";

// The real screens of the product (a local production build with its clock on a working Monday,
// 1920 x 1200, light and dark) and the parts of them this page looks at. A region is `[x, y, width, height]` in the picture's own pixels.
export type Region = readonly [x: number, y: number, width: number, height: number];

export type ShotName =
  | "amara-home"
  | "amara-leave"
  | "amara-attendance"
  | "mateo-approvals"
  | "mateo-team"
  | "lina-dashboard"
  | "lina-hiring"
  | "org-chart";

export type Shot = {
  light: StaticImageData;
  dark: StaticImageData;
  /** What the screen shows, for someone who cannot see it. */
  alt: string;
  /**
   * The part a phone shows, close enough to read: whole cards, cut in the white between them (a
   * table is cut in the gap between two of its columns).
   */
  closeUp: Region;
};

export const shots: Record<ShotName, Shot> = {
  "amara-home": {
    light: amaraHomeLight,
    dark: amaraHomeDark,
    alt: "Amara's home in Tenure: checked in this morning, her two waiting requests, announcements, leave balances, upcoming holidays and celebrations.",
    closeUp: [1379, 277, 498, 578],
  },
  "amara-leave": {
    light: amaraLeaveLight,
    dark: amaraLeaveDark,
    alt: "Amara's leave page: 22.5 days of annual leave available, 10 sick days, and her four requests, one of them waiting.",
    closeUp: [1379, 164, 498, 594],
  },
  "amara-attendance": {
    light: amaraAttendanceLight,
    dark: amaraAttendanceDark,
    alt: "Amara's attendance: checked in today, and December day by day with the hours of each and one incomplete day.",
    closeUp: [1379, 250, 498, 666],
  },
  "mateo-approvals": {
    light: mateoApprovalsLight,
    dark: mateoApprovalsDark,
    alt: "Mateo's approvals: three requests from his team wait for his decision, two of them from Amara.",
    closeUp: [383, 277, 498, 495],
  },
  "mateo-team": {
    light: mateoTeamLight,
    dark: mateoTeamDark,
    alt: "Mateo's team: his four direct reports today, three of them checked in, three requests waiting for him, and nobody away in the next seven days.",
    closeUp: [1379, 250, 498, 610],
  },
  "lina-dashboard": {
    light: linaDashboardLight,
    dark: linaDashboardDark,
    alt: "Lina's dashboard: 40 current employees, sixteen waiting decisions by kind, sign-ins and absences of the last seven days, new hires, people leaving and birthdays.",
    closeUp: [880, 250, 500, 508],
  },
  "lina-hiring": {
    light: linaHiringLight,
    dark: linaHiringDark,
    alt: "Hiring: five candidates with their stage, from offer released to hired.",
    closeUp: [383, 325, 648, 622],
  },
  "org-chart": {
    light: orgChartLight,
    dark: orgChartDark,
    alt: "The org chart: Northstar Labs, its chief executive and the reporting lines below her.",
    closeUp: [933, 386, 544, 518],
  },
};
