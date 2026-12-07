import { useQueryClient } from "@tanstack/react-query";
import { getListRecordCommentsQueryKey } from "@/lib/api/generated/people/people";

// A company comment added, edited or deleted refreshes that company's loaded pages of record
// comments (WEB-18); another record's comments stay cached.
export function useInvalidateCompanyComments(companyId: string) {
  const queryClient = useQueryClient();
  return () =>
    queryClient.invalidateQueries({
      predicate: ({ queryKey: [path, params] }) =>
        path === getListRecordCommentsQueryKey()[0] &&
        typeof params === "object" &&
        params !== null &&
        "companyId" in params &&
        params.companyId === companyId,
    });
}
