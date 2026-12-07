import { useQueryClient } from "@tanstack/react-query";
import { getListRecordCommentsQueryKey } from "@/lib/api/generated/people/people";

// A comment added, edited or deleted refreshes every loaded page of record comments (WEB-18).
// The comments of one record and of a company share the list's path, so its key reaches both.
export function useInvalidateRecordComments() {
  const queryClient = useQueryClient();
  return () => queryClient.invalidateQueries({ queryKey: getListRecordCommentsQueryKey() });
}
