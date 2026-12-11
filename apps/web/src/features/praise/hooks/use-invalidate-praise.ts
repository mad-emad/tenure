"use client";

import { type QueryKey, useQueryClient } from "@tanstack/react-query";
import { getListMyNotificationsQueryKey } from "@/lib/api/generated/notifications/notifications";
import { getGetPraiseQueryKey, getListPraiseQueryKey } from "@/lib/api/generated/praise/praise";

export function useInvalidatePraise() {
  const client = useQueryClient();
  return async (id?: string) => {
    const keys: QueryKey[] = [getListPraiseQueryKey(), getListMyNotificationsQueryKey()];
    if (id) {
      keys.push(getGetPraiseQueryKey(id));
    }
    await Promise.all(keys.map((queryKey) => client.invalidateQueries({ queryKey })));
  };
}
