"use client";

import { BellIcon, CheckIcon } from "lucide-react";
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

  return (
    <div
      className={cn(
        "flex items-start gap-3 transition-colors",
        compact ? "rounded-md px-2 py-2" : "px-4 py-3",
        unread ? "bg-accent/40" : "hover:bg-accent/20",
      )}
    >
      <Link
        href={href}
        onClick={open}
        className="flex min-w-0 flex-1 items-start gap-3 text-start focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
      >
        <div className="relative mt-0.5 shrink-0">
          {item.actorName ? (
            <Avatar name={item.actorName} pictureUrl={item.actorPictureUrl} size={32} />
          ) : (
            <span className="flex size-8 items-center justify-center rounded-full bg-muted text-muted-foreground">
              <BellIcon aria-hidden className="size-4" />
            </span>
          )}
          {unread ? (
            <span
              aria-hidden
              className="absolute -end-0.5 -top-0.5 size-2.5 rounded-full bg-primary ring-2 ring-background"
            />
          ) : null}
        </div>
        <div className="flex min-w-0 flex-1 flex-col gap-0.5">
          <p className={cn("text-sm break-words", unread && "font-medium")}>
            {notificationMessage(item)}
            {unread ? <span className="sr-only"> (unread)</span> : null}
          </p>
          <span className="text-xs text-muted-foreground">
            <DateText value={item.createdAt} show="relative" />
          </span>
        </div>
      </Link>
      {showMarkAction && unread ? (
        <Button
          type="button"
          variant="ghost"
          size="sm"
          className="shrink-0"
          aria-label="Mark read"
          onClick={() => void onMarkRead(item.id).catch(() => undefined)}
        >
          <CheckIcon aria-hidden className="size-4" />
          <span className="hidden sm:inline">Mark read</span>
        </Button>
      ) : null}
    </div>
  );
}
