import { useQueryClient } from "@tanstack/react-query";
import {
  getListDepartmentOptionsQueryKey,
  getListDepartmentsQueryKey,
} from "@/lib/api/generated/organization/organization";

// Every department change refreshes the same queries: each page and search of the list, and the
// options of every department picker (WEB-18).
export function useInvalidateDepartments() {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: getListDepartmentsQueryKey() }),
      queryClient.invalidateQueries({ queryKey: getListDepartmentOptionsQueryKey() }),
    ]);
}
