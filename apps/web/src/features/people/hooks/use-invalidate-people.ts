import { useQueryClient } from "@tanstack/react-query";
import {
  getGetEmployeeProfileQueryKey,
  getGetEmployeeQueryKey,
  getGetMyProfileQueryKey,
  getListDirectoryQueryKey,
  getListEmployeesQueryKey,
} from "@/lib/api/generated/people/people";

// Every change to a person refreshes the same queries (WEB-18): each page and search of the people
// list and of the directory, and the signed-in person's own profile, which may be the one changed.
// Given the person's id it also refreshes their card and private profile, whose keys are the
// record's paths, so the list keys do not reach them. A change to a person can move their manager's
// and reports' cards too, so the record queries of other people are left to their own refresh.
export function useInvalidatePeople(id?: string) {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: getListEmployeesQueryKey() }),
      queryClient.invalidateQueries({ queryKey: getListDirectoryQueryKey() }),
      queryClient.invalidateQueries({ queryKey: getGetMyProfileQueryKey() }),
      ...(id === undefined
        ? []
        : [
            queryClient.invalidateQueries({
              queryKey: getGetEmployeeQueryKey(id),
            }),
            queryClient.invalidateQueries({
              queryKey: getGetEmployeeProfileQueryKey(id),
            }),
          ]),
    ]);
}
