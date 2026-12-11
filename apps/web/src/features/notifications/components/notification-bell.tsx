"use client";

import { BellIcon, CheckCheckIcon } from "lucide-react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useEffect, useRef, useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { SidebarMenuButton } from "@/components/ui/sidebar";
import { Skeleton } from "@/components/ui/skeleton";
import { useListMyNotifications } from "@/lib/api/generated/notifications/notifications";
import { routes } from "@/lib/routes";
import { useReadActions } from "../hooks/use-read-actions";
import { formatUnreadCount } from "../notification-format";
import { NotificationRow } from "./notification-row";

// The bell in the sidebar footer (10-interface.md UI-52, 02-rules/notifications.md NTF-24,
// 05-architecture.md WEB-33, ARCH-26). Keeps exported name and zero props.
export function NotificationBell() {
  const { open, setOpen, query, markOne, markAll, unreadCount, active } = useBell();
  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <SidebarMenuButton
          type="button"
          isActive={active}
          tooltip={
            unreadCount > 0 ? `Notifications (${formatUnreadCount(unreadCount)})` : "Notifications"
          }
        >
          <BellIcon aria-hidden />
          <span className="flex-1 truncate">Notifications</span>
          {unreadCount > 0 ? (
            <Badge variant="default" className="ms-auto px-1.5 py-0 text-xs tabular-nums">
              {formatUnreadCount(unreadCount)}
              <span className="sr-only"> unread</span>
            </Badge>
          ) : null}
        </SidebarMenuButton>
      </PopoverTrigger>
      <PopoverContent align="start" side="top" className="w-80 p-0 sm:w-96">
        <div className="flex items-center justify-between border-b px-3 py-2">
          <h2 className="text-sm font-semibold">Notifications</h2>
          {unreadCount > 0 ? (
            <Button
              type="button"
              variant="ghost"
              size="sm"
              pending={markAll.isPending}
              onClick={() => markAll.mutate()}
            >
              <CheckCheckIcon aria-hidden className="size-4" />
              Mark all as read
            </Button>
          ) : null}
        </div>
        <div className="max-h-96 overflow-y-auto p-1">
          {query.isPending ? (
            <div aria-busy="true" className="flex flex-col gap-2 p-2">
              <span className="sr-only">Loading notifications</span>
              <Skeleton className="h-12 w-full" />
              <Skeleton className="h-12 w-full" />
              <Skeleton className="h-12 w-full" />
            </div>
          ) : query.isError ? (
            <ErrorState error={query.error} onRetry={() => void query.refetch()} />
          ) : query.data.items.length === 0 ? (
            <EmptyState icon={BellIcon} title="You have no notifications yet." />
          ) : (
            <ul className="flex flex-col gap-0.5">
              {query.data.items.map((item) => (
                <li key={item.id}>
                  <NotificationRow
                    item={item}
                    compact
                    onOpen={() => setOpen(false)}
                    onMarkRead={(id) => markOne.mutateAsync({ id })}
                  />
                </li>
              ))}
            </ul>
          )}
        </div>
        <div className="border-t p-2">
          <Button asChild variant="ghost" size="sm" className="w-full justify-center">
            <Link href={routes.notifications} onClick={() => setOpen(false)}>
              View all notifications
            </Link>
          </Button>
        </div>
      </PopoverContent>
    </Popover>
  );
}

function useBell() {
  const pathname = usePathname();
  const [open, setOpen] = useState(false);
  const { markOne, markAll, invalidate } = useReadActions();
  const lastPath = useRef(pathname);

  const query = useListMyNotifications(
    { page: 1, pageSize: 10 },
    { query: { refetchInterval: 60_000, refetchOnWindowFocus: true } },
  );
  // Refresh after navigation (NTF-24).
  useEffect(() => {
    if (lastPath.current !== pathname) {
      lastPath.current = pathname;
      void invalidate();
    }
  }, [pathname, invalidate]);

  const unreadCount = query.data?.unreadCount ?? 0;
  const active = pathname === routes.notifications;

  return { open, setOpen, query, markOne, markAll, unreadCount, active };
}
