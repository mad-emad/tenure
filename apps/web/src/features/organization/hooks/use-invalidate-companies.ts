import { useQueryClient } from "@tanstack/react-query";
import {
  getGetCompanyQueryKey,
  getListCompaniesQueryKey,
  getListCompanyOptionsQueryKey,
} from "@/lib/api/generated/organization/organization";

// Every company change refreshes each page and search of the list and the options of every
// company picker (WEB-18); given the company's id, also that company's own query, whose key the
// list key's prefix does not reach. A parent change shows in other rows, so the whole list goes.
export function useInvalidateCompanies(id?: string) {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: getListCompaniesQueryKey() }),
      queryClient.invalidateQueries({ queryKey: getListCompanyOptionsQueryKey() }),
      ...(id === undefined
        ? []
        : [queryClient.invalidateQueries({ queryKey: getGetCompanyQueryKey(id) })]),
    ]);
}
