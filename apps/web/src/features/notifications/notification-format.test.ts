import { describe, expect, it } from "vitest";
import { type NotificationItem, NotificationKind } from "@/lib/api/generated/model";
import {
  formatUnreadCount,
  notificationMessage,
  notificationTargetHref,
} from "./notification-format";

const baseItem = (
  type: NotificationKind,
  displayValues: Record<string, string> = {},
  entityType = "Announcement",
): NotificationItem => ({
  id: "n-1",
  type,
  entityType,
  entityId: "entity-1",
  actorId: "actor-1",
  actorName: "Sara Ruiz",
  actorPictureUrl: null,
  displayValues,
  createdAt: "2027-06-15T10:00:00Z",
  readAt: null,
});

describe("notification-format", () => {
  it("produces a message and internal route for every NotificationKind", () => {
    for (const kind of Object.values(NotificationKind)) {
      const item = baseItem(kind);
      expect(notificationMessage(item).length).toBeGreaterThan(5);
      expect(notificationTargetHref(item, "self-1").startsWith("/")).toBe(true);
    }
  });

  it("formats candidate task assignments with the keys the API sends", () => {
    const item = baseItem(
      NotificationKind.candidateTaskAssigned,
      { taskName: "Team interview", candidateName: "Sebastián Herrera" },
      "CandidateTask",
    );
    expect(notificationMessage(item)).toBe(
      'Sara Ruiz assigned you feedback task "Team interview" for Sebastián Herrera.',
    );
  });

  it("formats expense decisions with the actor name and title", () => {
    const item = baseItem(
      NotificationKind.expenseDecided,
      { title: "Client visit, Lisbon", decision: "Approved" },
      "ExpenseRequest",
    );
    expect(notificationMessage(item)).toBe(
      'Sara Ruiz approved your expense request "Client visit, Lisbon".',
    );
    expect(notificationTargetHref(item, "self-1")).toBe("/expenses/entity-1");
  });

  it("appends the comment fragment for announcement comment mentions", () => {
    const item = baseItem(
      NotificationKind.mentionedInAnnouncement,
      { title: "All-hands recap", commentId: "comment-9" },
      "Announcement",
    );
    expect(notificationTargetHref(item, "self-1")).toBe(
      "/announcements/entity-1#comment-comment-9",
    );
  });

  it("caps unread count display at 99+", () => {
    expect(formatUnreadCount(0)).toBe("0");
    expect(formatUnreadCount(6)).toBe("6");
    expect(formatUnreadCount(99)).toBe("99");
    expect(formatUnreadCount(100)).toBe("99+");
    expect(formatUnreadCount(250)).toBe("99+");
  });
});
