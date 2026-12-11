import { notify } from "@/components/shared/notify";
import { problemMessage } from "@/lib/api/problem";
import {
  useMarkNotificationRead,
  useMarkAllNotificationsRead,
} from "@/lib/api/generated/notifications/notifications";
import { useInvalidateNotifications } from "./use-invalidate-notifications";
export function useReadActions() {
  const invalidate = useInvalidateNotifications();
  const markOne = useMarkNotificationRead({
    mutation: {
      onSuccess: invalidate,
      onError: (error) => notify.error(problemMessage(error)),
    },
  });
  const markAll = useMarkAllNotificationsRead({
    mutation: {
      onSuccess: async () => {
        await invalidate();
        notify.success("All notifications marked as read.");
      },
      onError: (error) => notify.error(problemMessage(error)),
    },
  });

  return { markOne, markAll, invalidate };
}
