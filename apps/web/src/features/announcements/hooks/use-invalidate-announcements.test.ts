import { it, expect } from "vitest";
import {
  getListAnnouncementCommentsQueryKey,
  getListAnnouncementCommentLikesQueryKey,
} from "@/lib/api/generated/announcements/announcements";
import { announcementKeys } from "./use-invalidate-announcements";
it("refreshes the thread and the affected comment likes", () => {
  const keys = announcementKeys("post", "reply");
  expect(keys).toContainEqual(getListAnnouncementCommentsQueryKey("post"));
  expect(keys).toContainEqual(getListAnnouncementCommentLikesQueryKey("post", "reply"));
  expect(keys).not.toContainEqual(getListAnnouncementCommentLikesQueryKey("post", "other"));
});
