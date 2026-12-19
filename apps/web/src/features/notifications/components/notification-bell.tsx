"use client";

import { ArrowRightUpIcon } from "@solar-icons/react/linear/arrow-right-up";
import { MenuDotsIcon } from "@solar-icons/react/linear/menu-dots";
import { BellIcon } from "@solar-icons/react/linear/bell";
import { CheckReadIcon } from "@solar-icons/react/linear/check-read";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useEffect, useRef, useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { Badge } from "@/components/ui/badge";
import { IconButton } from "@/components/ui/icon-button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { ScrollArea } from "@/components/ui/scroll-area";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { SidebarMenuButton } from "@/components/ui/sidebar";
import { Skeleton } from "@/components/ui/skeleton";
import { useListMyNotifications } from "@/lib/api/generated/notifications/notifications";
import { routes } from "@/lib/routes";
import { useReadActions } from "../hooks/use-read-actions";
import { formatUnreadCount } from "../notification-format";
import { NotificationRow } from "./notification-row";

// The bell in the sidebar footer (10-interface.md UI-52, 02-rules/notifications.md NTF-24,
// 05-architecture.md WEB-33). The shell places it by name, so it keeps its name and zero props.
export function NotificationBell() {
  const { open, setOpen, query, markOne, markAll, unreadCount, active } = useBell();
  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <SidebarMenuButton type="button" isActive={active} tooltip="Notifications">
          <BellIcon aria-hidden />
          <span className="flex-1 truncate">Notifications</span>
          {unreadCount > 0 ? (
            // A one-digit count is a circle; longer counts grow into a pill around it.
            <Badge variant="default" className="ms-auto h-5 min-w-5 justify-center px-1 py-0">
              {formatUnreadCount(unreadCount)}
              <span className="sr-only"> unread</span>
            </Badge>
          ) : null}
        </SidebarMenuButton>
      </PopoverTrigger>
      {/* The glass of every popover (UI-52), the bell's width. */}
      <PopoverContent
        align="start"
        side="top"
        className="w-88"
        // Focus the panel itself on open, so the first button's tooltip does not pop up unasked;
        // Tab still moves into the panel's controls.
        onOpenAutoFocus={(event) => {
          event.preventDefault();
          if (event.currentTarget instanceof HTMLElement) event.currentTarget.focus();
        }}
      >
        <div className="flex h-10 shrink-0 items-center gap-1 ps-2.5">
          <h2 className="me-auto font-semibold">Notifications</h2>
          <PanelMenu
            canMarkAll={unreadCount > 0 && !markAll.isPending}
            onMarkAll={() => markAll.mutate()}
            onLeave={() => setOpen(false)}
          />
        </div>
        <ScrollArea className="max-h-canvas">
          <PanelBody
            query={query}
            onOpen={() => setOpen(false)}
            onMarkRead={(id) => markOne.mutateAsync({ id })}
          />
        </ScrollArea>
      </PopoverContent>
    </Popover>
  );
}

// The panel's two actions behind one dots button, in a menu of the same dark glass.
function PanelMenu({
  canMarkAll,
  onMarkAll,
  onLeave,
}: {
  canMarkAll: boolean;
  onMarkAll: () => void;
  onLeave: () => void;
}) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <IconButton label="Notification options">
          <MenuDotsIcon aria-hidden />
        </IconButton>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuItem disabled={!canMarkAll} onSelect={onMarkAll}>
          <CheckReadIcon aria-hidden />
          Mark all as read
        </DropdownMenuItem>
        <DropdownMenuItem asChild>
          <Link href={routes.notifications} onClick={onLeave}>
            <ArrowRightUpIcon aria-hidden className="rtl:-scale-x-100" />
            All notifications
          </Link>
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

function PanelBody({
  query,
  onOpen,
  onMarkRead,
}: {
  query: ReturnType<typeof useBell>["query"];
  onOpen: () => void;
  onMarkRead: (id: string) => Promise<unknown>;
}) {
  if (query.isPending) {
    return (
      <div aria-busy="true" className="flex flex-col gap-1">
        <span className="sr-only">Loading notifications</span>
        <Skeleton className="h-16 w-full" />
        <Skeleton className="h-16 w-full" />
        <Skeleton className="h-16 w-full" />
      </div>
    );
  }
  if (query.isError) {
    return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  }
  const items = query.data.items;
  if (items.length === 0) {
    return (
      <div className="flex flex-col items-center gap-1 px-6 py-16 text-center">
        <p className="font-semibold">No notifications yet</p>
        <p className="text-sm text-muted-foreground">
          You will hear here when a request needs you or something changes for you.
        </p>
      </div>
    );
  }
  // Newest first, as the API sends them; unread ones carry a dot instead of a group heading.
  return (
    // A small inset on both sides, so a row's hover fill stays clear of the panel's edge and its
    // scrollbar.
    <ul className="flex flex-col px-1">
      {items.map((item) => (
        <li key={item.id}>
          <NotificationRow item={item} compact onOpen={onOpen} onMarkRead={onMarkRead} />
        </li>
      ))}
    </ul>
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
