import { useQueryClient } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { getGetOrganizationSettingsQueryKey } from "@/lib/api/generated/organization/organization";

// A settings change refreshes the settings query and the session the server layout read, whose
// name, logo, time zone and currency every screen shows (ORG-06, ORG-07, WEB-21).
export function useInvalidateSettings() {
  const queryClient = useQueryClient();
  const router = useRouter();
  return async () => {
    await queryClient.invalidateQueries({ queryKey: getGetOrganizationSettingsQueryKey() });
    router.refresh();
  };
}
