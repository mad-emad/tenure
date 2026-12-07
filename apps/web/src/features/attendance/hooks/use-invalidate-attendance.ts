import { type QueryClient, type QueryKey, useQueryClient } from "@tanstack/react-query";

// The query keys of the generated client start with the request path, so a key's first element
// says which resource it holds. A change to punches, leave, a shift or a holiday can move any
// day's status, so every attendance read is refreshed together (WEB-18).
const attendancePaths = [
  "/api/v1/me/attendance",
  "/api/v1/attendance-days",
  "/api/v1/team/attendance-days",
];

const correctionPaths = [
  "/api/v1/me/attendance-corrections",
  "/api/v1/team/attendance-corrections",
  "/api/v1/attendance-corrections",
];

/** Whether a query key's path starts with one of the paths (a record's path included). */
export function keyStartsWith(key: QueryKey, paths: string[]): boolean {
  const path = key[0];
  return (
    typeof path === "string" &&
    paths.some((p) => path === p || path.startsWith(`${p}/`) || path.startsWith(`${p}?`))
  );
}

export function invalidatePaths(client: QueryClient, paths: string[]) {
  return client.invalidateQueries({ predicate: (query) => keyStartsWith(query.queryKey, paths) });
}

/** After a check-in, an admin edit or "mark full day": every attendance read. */
export function useInvalidateAttendance() {
  const queryClient = useQueryClient();
  return () => invalidatePaths(queryClient, attendancePaths);
}

/** After a correction is filed or decided: the correction lists, the record, and the days. */
export function useInvalidateCorrections() {
  const queryClient = useQueryClient();
  return () => invalidatePaths(queryClient, [...correctionPaths, ...attendancePaths]);
}
