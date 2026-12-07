import { useQueryClient } from "@tanstack/react-query";
import {
  getGetDepartmentQueryKey,
  getGetOrgChartQueryKey,
  getListDepartmentOptionsQueryKey,
  getListDepartmentsQueryKey,
} from "@/lib/api/generated/organization/organization";

// Every department change refreshes the same queries: each page and search of the list, the
// options of every department picker (WEB-18) and the org chart, whose cards show the department
// (ORG-36). A change to one department also refreshes that department's own query; its key is the
// record's path, so the list key's prefix does not reach it.
export function useInvalidateDepartments(id?: string) {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: getListDepartmentsQueryKey() }),
      queryClient.invalidateQueries({ queryKey: getListDepartmentOptionsQueryKey() }),
      queryClient.invalidateQueries({ queryKey: getGetOrgChartQueryKey() }),
      ...(id === undefined
        ? []
        : [queryClient.invalidateQueries({ queryKey: getGetDepartmentQueryKey(id) })]),
    ]);
}
