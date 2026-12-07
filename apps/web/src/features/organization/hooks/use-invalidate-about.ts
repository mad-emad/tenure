import { useQueryClient } from "@tanstack/react-query";
import { getGetAboutQueryKey } from "@/lib/api/generated/organization/organization";

// The About page is one query (ORG-40): its texts, images, milestones and board members all
// refresh it (WEB-18).
export function useInvalidateAbout() {
  const queryClient = useQueryClient();
  return () => queryClient.invalidateQueries({ queryKey: getGetAboutQueryKey() });
}
