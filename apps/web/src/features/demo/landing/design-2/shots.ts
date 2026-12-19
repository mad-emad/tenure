import amaraDashboardDark from "../assets/product/amara-dashboard-dark.webp";
import amaraDashboardLight from "../assets/product/amara-dashboard-light.webp";
import linaAttendanceDark from "../assets/product/lina-attendance-dark.webp";
import linaAttendanceLight from "../assets/product/lina-attendance-light.webp";
import linaHomeDark from "../assets/product/lina-home-dark.webp";
import linaHomeLight from "../assets/product/lina-home-light.webp";
import linaLeaveDark from "../assets/product/lina-leave-dark.webp";
import linaLeaveLight from "../assets/product/lina-leave-light.webp";
import mateoApprovalsDark from "../assets/product/mateo-approvals-dark.webp";
import mateoApprovalsLight from "../assets/product/mateo-approvals-light.webp";

// The real screens of the product this page shows (staging, 1920 × 1200, one file per theme).
// Every picture of the product here is one of these, whole or looked at through a window.
export const screens = {
  linaHome: { light: linaHomeLight, dark: linaHomeDark },
  linaLeave: { light: linaLeaveLight, dark: linaLeaveDark },
  linaAttendance: { light: linaAttendanceLight, dark: linaAttendanceDark },
  mateoApprovals: { light: mateoApprovalsLight, dark: mateoApprovalsDark },
  amaraDashboard: { light: amaraDashboardLight, dark: amaraDashboardDark },
} as const;

export type ScreenName = keyof typeof screens;

/** A rectangle on a screen, in the file's own pixels (1920 × 1200). */
export type Box = { x: number; y: number; width: number; height: number };

export const screenSize = { width: 1920, height: 1200 } as const;
