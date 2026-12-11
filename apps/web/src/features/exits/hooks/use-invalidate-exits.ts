import { useQueryClient, type QueryKey } from "@tanstack/react-query";
import {
  getGetExitQueryKey,
  getGetExitCountsQueryKey,
  getGetMyExitQueryKey,
  getListExitsQueryKey,
} from "@/lib/api/generated/exits/exits";
import {
  getGetEmployeeProfileQueryKey,
  getGetEmployeeQueryKey,
  getListEmployeesQueryKey,
  getListDirectoryQueryKey,
} from "@/lib/api/generated/people/people";
import { getListMyNotificationsQueryKey } from "@/lib/api/generated/notifications/notifications";
export function exitKeys(id: string, employeeId: string): QueryKey[] {
  return [
    getGetExitCountsQueryKey(),
    getGetMyExitQueryKey(),
    getListExitsQueryKey(),
    getGetExitQueryKey(id),
    getGetEmployeeProfileQueryKey(employeeId),
    getGetEmployeeQueryKey(employeeId),
    getListEmployeesQueryKey(),
    getListDirectoryQueryKey(),
    getListMyNotificationsQueryKey(),
  ];
}
export function useInvalidateExits() {
  const client = useQueryClient();
  return async (id: string, employeeId: string) => {
    await Promise.all(
      exitKeys(id, employeeId).map((queryKey) => client.invalidateQueries({ queryKey })),
    );
  };
}
