import type { StaticImageData } from "next/image";
import amaraDashboardDark from "../assets/product/amara-dashboard-dark.webp";
import amaraDashboardLight from "../assets/product/amara-dashboard-light.webp";
import amaraHiringDark from "../assets/product/amara-hiring-dark.webp";
import amaraHiringLight from "../assets/product/amara-hiring-light.webp";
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

/** One real screen of the product, as staging shows it in each theme (1920 by 1200). */
export type Screen = { light: StaticImageData; dark: StaticImageData };

export const screens = {
  linaHome: { light: linaHomeLight, dark: linaHomeDark },
  linaLeave: { light: linaLeaveLight, dark: linaLeaveDark },
  mateoApprovals: { light: mateoApprovalsLight, dark: mateoApprovalsDark },
  mateoTeam: { light: mateoTeamLight, dark: mateoTeamDark },
  amaraDashboard: { light: amaraDashboardLight, dark: amaraDashboardDark },
  amaraHiring: { light: amaraHiringLight, dark: amaraHiringDark },
  orgChart: { light: orgChartLight, dark: orgChartDark },
} satisfies Record<string, Screen>;

/**
 * The part of a screen a frame shows: its left and top corner and its width, in the picture's own
 * pixels. The frame's shape decides how much height that takes.
 */
export type Region = { x: number; y: number; width: number };

export const whole: Region = { x: 0, y: 0, width: 1920 };
