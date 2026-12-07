import { type QueryClient, type QueryKey, useQueryClient } from "@tanstack/react-query";
import {
  getGetAttendanceCorrectionQueryKey,
  getGetMyAttendanceQueryKey,
  getGetPersonAttendanceQueryKey,
  getListAttendanceCorrectionsQueryKey,
  getListAttendanceDaysQueryKey,
  getListMyAttendanceCorrectionsQueryKey,
  getListTeamAttendanceCorrectionsQueryKey,
  getListTeamAttendanceDaysQueryKey,
} from "@/lib/api/generated/attendance/attendance";

/**
 * What a change refreshes, named by the generated key helpers so a renamed route breaks here at
 * compile time (WEB-18): `lists` are list or single keys, each matching every page and filter of
 * it; `records` are record helpers, each matching that record for any id, because one change
 * (a punch, "mark full day", a shift) can move many people's records at once.
 */
export type Invalidation = {
  lists: QueryKey[];
  records: ((id: string) => QueryKey)[];
};

export function invalidate(client: QueryClient, { lists, records }: Invalidation) {
  const prefixes = records.map((key) => String(key("")[0]));
  return Promise.all([
    ...lists.map((queryKey) => client.invalidateQueries({ queryKey })),
    client.invalidateQueries({
      predicate: ({ queryKey: [path] }) =>
        typeof path === "string" && prefixes.some((prefix) => path.startsWith(prefix)),
    }),
  ]);
}

/**
 * Every attendance read: a change to punches, leave, a shift or a holiday can move any day's
 * status, so they refresh together.
 */
export const attendanceReads: Invalidation = {
  lists: [
    getGetMyAttendanceQueryKey(),
    getListAttendanceDaysQueryKey(),
    getListTeamAttendanceDaysQueryKey(),
  ],
  records: [getGetPersonAttendanceQueryKey],
};

const correctionReads: Invalidation = {
  lists: [
    getListMyAttendanceCorrectionsQueryKey(),
    getListTeamAttendanceCorrectionsQueryKey(),
    getListAttendanceCorrectionsQueryKey(),
  ],
  records: [getGetAttendanceCorrectionQueryKey],
};

/** After a check-in, an admin edit or "mark full day": every attendance read. */
export function useInvalidateAttendance() {
  const queryClient = useQueryClient();
  return () => invalidate(queryClient, attendanceReads);
}

/** After a correction is filed or decided: the correction lists, the record, and the days. */
export function useInvalidateCorrections() {
  const queryClient = useQueryClient();
  return () =>
    invalidate(queryClient, {
      lists: [...correctionReads.lists, ...attendanceReads.lists],
      records: [...correctionReads.records, ...attendanceReads.records],
    });
}
