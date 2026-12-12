// @vitest-environment happy-dom
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { type NotificationItem, NotificationKind } from "@/lib/api/generated/model";
import { NotificationRow } from "./notification-row";

vi.mock("@/lib/session/session-provider", () => ({
  useSession: () => ({ user: { employeeId: "e1" } }),
}));
vi.mock("@/components/shared/format", () => ({
  DateText: ({ value }: { value: string }) => value,
}));

afterEach(cleanup);

const commentId = "0190f3a2-7b1c-7d2e-8f3a-1b2c3d4e5f60";

function item(readAt: string | null): NotificationItem {
  return {
    id: "n1",
    type: NotificationKind.mentionedInAnnouncement,
    entityType: "Announcement",
    entityId: "a1",
    actorId: "e2",
    actorName: "Sofia Lind",
    actorPictureUrl: null,
    displayValues: { title: "All-hands recap", commentId },
    createdAt: "2027-06-15T10:00:00Z",
    readAt,
  };
}

function renderRow(readAt: string | null) {
  const onMarkRead = vi.fn(async () => undefined);
  const onOpen = vi.fn();
  render(<NotificationRow item={item(readAt)} onMarkRead={onMarkRead} onOpen={onOpen} />);
  const link = screen.getByRole("link", { name: /Sofia Lind mentioned you/ });
  // Clicking would also navigate; the test only checks what the row does itself.
  link.addEventListener("click", (event) => event.preventDefault());
  return { link, onMarkRead, onOpen };
}

describe("NotificationRow (NTF-06)", () => {
  it("is a link to the target, so it can open in a new tab", () => {
    const { link } = renderRow(null);
    expect(link.getAttribute("href")).toBe(`/announcements/a1#comment-${commentId}`);
  });

  it("marks an unread notification read when opened", () => {
    const { link, onMarkRead, onOpen } = renderRow(null);
    fireEvent.click(link);
    expect(onMarkRead).toHaveBeenCalledWith("n1");
    expect(onOpen).toHaveBeenCalledOnce();
  });

  it("does not mark a read notification again", () => {
    const { link, onMarkRead } = renderRow("2027-06-15T11:00:00Z");
    fireEvent.click(link);
    expect(onMarkRead).not.toHaveBeenCalled();
  });
});
