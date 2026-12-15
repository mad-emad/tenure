"use client";

import { BellIcon } from "@solar-icons/react/linear/bell";
import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import Link from "next/link";
import { Avatar } from "@/components/shared/avatar";
import { DateText } from "@/components/shared/format";
import { Button } from "@/components/ui/button";
import type { NotificationItem } from "@/lib/api/generated/model";
import { useSession } from "@/lib/session/session-provider";
import { cn } from "@/lib/utils";
import { notificationMessage, notificationTargetHref } from "../notification-format";

type NotificationRowProps = {
  item: NotificationItem;
  onMarkRead: (id: string) => Promise<unknown>;
  onOpen?: () => void;
  showMarkAction?: boolean;
  compact?: boolean;
};
export function NotificationRow({
  item,
  onMarkRead,
  onOpen,
  showMarkAction = false,
  compact = false,
}: NotificationRowProps) {
  const { user } = useSession();
  const unread = item.readAt === null;
  const href = notificationTargetHref(item, user.employeeId);

  // A link, so it opens in a new tab and reads as navigation; opening it marks it read (NTF-06).
  // Client navigation keeps the page alive, so the request finishes after the route changes; a
  // failed mark-read leaves it unread and never blocks the target.
  function open() {
    onOpen?.();
    if (unread) void onMarkRead(item.id).catch(() => undefined);
  }

  const quiet = "text-muted-foreground";
  return (
    // Unread is a dot at the end and full-strength words, not a filled row, so the list stays
    // calm; the row fills with `accent` only under the pointer (on the bell's glass that is the
    // text colour at 10%). The padding belongs to the link, so the whole row opens the
    // notification, edges included.
    <div
      className={cn(
        "group/row flex gap-3 rounded-md transition-colors duration-150 ease-out hover:bg-accent",
        !compact && "pe-2",
      )}
    >
      <Link
        href={href}
        onClick={open}
        className={cn(
          "flex min-w-0 flex-1 items-start gap-3 rounded-md text-start focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-ring",
          compact ? "p-2.5" : "py-3 ps-3.5",
        )}
      >
        <RowAvatar item={item} compact={compact} />
        <div className="flex min-w-0 flex-1 flex-col gap-0.5">
          <p className={cn("text-sm break-words", compact && "line-clamp-2", !unread && quiet)}>
            {notificationMessage(item)}
            {unread ? <span className="sr-only"> (unread)</span> : null}
          </p>
          <span className={cn("text-xs", quiet)}>
            <DateText value={item.createdAt} show="relative" />
          </span>
        </div>
        {unread ? (
          <span aria-hidden className="mt-1.5 size-2 shrink-0 rounded-full bg-info-foreground" />
        ) : null}
      </Link>
      {showMarkAction && unread ? (
        <Button
          type="button"
          variant="ghost"
          className="shrink-0 self-center"
          aria-label="Mark read"
          onClick={() => void onMarkRead(item.id).catch(() => undefined)}
        >
          <CheckCircleIcon aria-hidden className="size-4" />
          <span className="hidden sm:inline">Mark read</span>
        </Button>
      ) : null}
    </div>
  );
}

// The actor's initials, or a bell for the system's own notices.
function RowAvatar({ item, compact }: { item: NotificationItem; compact: boolean }) {
  return (
    <div className="relative mt-0.5 shrink-0">
      {item.actorName ? (
        // The initials sit on `muted`, the hover fill's own tone, so under the pointer they
        // change to `background` to stay a distinct circle (on the glass, both are translucent).
        <Avatar
          name={item.actorName}
          pictureUrl={item.actorPictureUrl}
          size={compact ? 24 : 32}
          className="*:transition-colors *:duration-150 group-hover/row:*:bg-background"
        />
      ) : (
        <span
          className={cn(
            "flex items-center justify-center rounded-full bg-muted text-muted-foreground transition-colors duration-150 group-hover/row:bg-background",
            compact ? "size-6" : "size-8",
          )}
        >
          <BellIcon aria-hidden className={compact ? "size-3.5" : "size-4"} />
        </span>
      )}
    </div>
  );
}
