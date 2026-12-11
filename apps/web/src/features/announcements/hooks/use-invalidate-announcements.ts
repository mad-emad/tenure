import { useQueryClient, type QueryKey } from "@tanstack/react-query";
import { getListMyNotificationsQueryKey } from "@/lib/api/generated/notifications/notifications";
import {
  getGetAnnouncementQueryKey,
  getListAnnouncementsQueryKey,
  getListAnnouncementCommentsQueryKey,
  getListAnnouncementLikesQueryKey,
  getListAnnouncementCommentLikesQueryKey,
  getListAnnouncementMentionableQueryKey,
} from "@/lib/api/generated/announcements/announcements";
export function announcementKeys(id: string, commentId?: string): QueryKey[] {
  const keys: QueryKey[] = [
    getListAnnouncementsQueryKey(),
    getGetAnnouncementQueryKey(id),
    getListAnnouncementCommentsQueryKey(id),
    getListAnnouncementLikesQueryKey(id),
    getListAnnouncementMentionableQueryKey(id),
    getListMyNotificationsQueryKey(),
  ];
  if (commentId) keys.push(getListAnnouncementCommentLikesQueryKey(id, commentId));
  return keys;
}
export function useInvalidateAnnouncements(id: string) {
  const client = useQueryClient();
  return async (commentId?: string) => {
    await Promise.all(
      announcementKeys(id, commentId).map((queryKey) => client.invalidateQueries({ queryKey })),
    );
  };
}
