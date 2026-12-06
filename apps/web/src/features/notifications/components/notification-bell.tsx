"use client";

import { BellIcon } from "lucide-react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { SidebarMenuButton } from "@/components/ui/sidebar";
import { routes } from "@/lib/routes";

// The bell in the sidebar footer (10-interface.md UI-52, 05-architecture.md WEB-33). Stub from
// WP-02: WP-18 adds the unread count as a `Badge` and keeps this name and props.
export function NotificationBell() {
  const active = usePathname() === routes.notifications;
  return (
    <SidebarMenuButton asChild isActive={active} tooltip="Notifications">
      <Link href={routes.notifications}>
        <BellIcon aria-hidden />
        <span>Notifications</span>
      </Link>
    </SidebarMenuButton>
  );
}
