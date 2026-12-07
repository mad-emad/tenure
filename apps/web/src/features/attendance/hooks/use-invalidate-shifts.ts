import { useQueryClient } from "@tanstack/react-query";
import { invalidatePaths } from "./use-invalidate-attendance";

// A shift, its holiday sets or an assignment changes which days are working days, so the shift
// lists and options, the holiday sets (their shift counts) and every attendance read refresh
// (WEB-18).
export const shiftPaths = [
  "/api/v1/shifts",
  "/api/v1/shift-assignments",
  "/api/v1/holiday-sets",
  "/api/v1/me/attendance",
  "/api/v1/attendance-days",
  "/api/v1/team/attendance-days",
];

/** After a shift, holiday set or shift change is saved or deleted. */
export function useInvalidateShifts() {
  const queryClient = useQueryClient();
  return () => invalidatePaths(queryClient, shiftPaths);
}
