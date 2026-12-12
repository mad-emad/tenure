"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { useCallback } from "react";
import { useSwitchDemoPerson } from "@/lib/api/generated/demo/demo";
import type { DemoPersonKey } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";

/** The home of a demo person: the Admin home for the HR Admin, the employee home otherwise. */
function demoHome(person: DemoPersonKey) {
  return person === "hrAdmin" ? routes.admin.dashboard : routes.home;
}

/**
 * Enters the demo as one of its three people (09-demo.md §2.1 step 7, DEMO-29): switches the
 * session unless it is already theirs, clears the whole query cache, and opens their home.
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
      router.push(demoHome(person));
      router.refresh();
    },
    [current, queryClient, router, switchPerson],
  );

  return { enter, pending: switchPerson.isPending };
}
