import { useQueryClient } from "@tanstack/react-query";
import {
  getGetHolidaySetQueryKey,
  getGetMyShiftQueryKey,
  getGetShiftQueryKey,
  getListHolidaySetOptionsQueryKey,
  getListHolidaySetsQueryKey,
  getListShiftAssignmentsQueryKey,
  getListShiftOptionsQueryKey,
  getListShiftsQueryKey,
} from "@/lib/api/generated/attendance/attendance";
import { attendanceReads, invalidate } from "./use-invalidate-attendance";

// A shift, its holiday sets or an assignment changes which days are working days, so the shift
// lists, records and options, the shift changes, the holiday sets (their shift counts), the
// person's own shift and every attendance read refresh (WEB-18).
/** After a shift, holiday set or shift change is saved or deleted. */
export function useInvalidateShifts() {
  const queryClient = useQueryClient();
  return () =>
    invalidate(queryClient, {
      lists: [
        getListShiftsQueryKey(),
        getListShiftOptionsQueryKey(),
        getListShiftAssignmentsQueryKey(),
        getListHolidaySetsQueryKey(),
        getListHolidaySetOptionsQueryKey(),
        getGetMyShiftQueryKey(),
        ...attendanceReads.lists,
      ],
      records: [getGetShiftQueryKey, getGetHolidaySetQueryKey, ...attendanceReads.records],
    });
}
