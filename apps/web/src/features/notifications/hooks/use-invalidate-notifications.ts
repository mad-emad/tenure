"use client";

import { useQueryClient } from "@tanstack/react-query";
import { getListMyNotificationsQueryKey } from "@/lib/api/generated/notifications/notifications";

export function useInvalidateNotifications() {
  const client = useQueryClient();
  return async () => {
    await client.invalidateQueries({ queryKey: getListMyNotificationsQueryKey() });
  };
}
