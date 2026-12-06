"use client";

import { ChevronsUpDownIcon, LogOutIcon, SettingsIcon, UserIcon } from "lucide-react";
import Link from "next/link";
import { useState } from "react";
import { Avatar } from "@/components/shared/avatar";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { SidebarMenuButton } from "@/components/ui/sidebar";
import { apiFetch } from "@/lib/api/fetcher";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";

// Interim: the generated call replaces this once WP-01 adds the endpoint (gap G-01).
async function signOut() {
  await apiFetch<undefined>("/api/v1/session", { method: "DELETE" });
  window.location.assign(routes.signIn);
}

// The person at the bottom of the sidebar (10-interface.md UI-52): "My profile", "Account
// settings" and "Sign out", which is confirmed with a plain ConfirmDialog (UI-29).
export function UserMenu() {
  const { user } = useSession();
  const [confirming, setConfirming] = useState(false);

  return (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <SidebarMenuButton
            tooltip={user.displayName}
            className="h-12 group-data-[collapsible=icon]:p-0"
          >
            <Avatar name={user.displayName} pictureUrl={user.pictureUrl} size={32} decorative />
            <span className="flex min-w-0 flex-1 flex-col text-start leading-tight">
              <span className="truncate font-medium">{user.displayName}</span>
              <span className="truncate text-xs text-muted-foreground">{user.email}</span>
            </span>
            <ChevronsUpDownIcon aria-hidden className="ms-auto" />
          </SidebarMenuButton>
        </DropdownMenuTrigger>
        <DropdownMenuContent
          side="top"
          align="start"
          className="w-(--radix-dropdown-menu-trigger-width) min-w-56"
        >
          <DropdownMenuLabel className="truncate">{user.email}</DropdownMenuLabel>
          <DropdownMenuSeparator />
          <DropdownMenuItem asChild>
            <Link href={routes.person(user.employeeId)}>
              <UserIcon aria-hidden />
              My profile
            </Link>
          </DropdownMenuItem>
          <DropdownMenuItem asChild>
            <Link href={routes.settings}>
              <SettingsIcon aria-hidden />
              Account settings
            </Link>
          </DropdownMenuItem>
          <DropdownMenuSeparator />
          <DropdownMenuItem onSelect={() => setConfirming(true)}>
            <LogOutIcon aria-hidden />
            Sign out
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
      <ConfirmDialog
        open={confirming}
        onOpenChange={setConfirming}
        title="Sign out?"
        description="You will be signed out on every device."
        confirmLabel="Sign out"
        onConfirm={signOut}
      />
    </>
  );
}
