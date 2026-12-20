"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { useCallback } from "react";
import { useSwitchDemoPerson } from "@/lib/api/generated/demo/demo";
import { DemoPersonKey } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";

/**
 * Enters the demo as one of its three people (09-demo.md §2.1 step 7, DEMO-29): switches the
 * session unless it is already theirs, clears the whole query cache, and opens that person's
 * home, the Admin dashboard for the HR Admin and Home for the other two (PROD-37).
 */
export function useEnterAs(current: DemoPersonKey | undefined) {
  const queryClient = useQueryClient();
  const router = useRouter();
  const switchPerson = useSwitchDemoPerson();

  const enter = useCallback(
    async (person: DemoPersonKey) => {
      if (person !== current) {
        await switchPerson.mutateAsync({ data: { person } });
      }
      queryClient.clear();
      router.push(person === DemoPersonKey.hrAdmin ? routes.admin.dashboard : routes.home);
      router.refresh();
    },
    [current, queryClient, router, switchPerson],
  );

  return { enter, pending: switchPerson.isPending };
}
