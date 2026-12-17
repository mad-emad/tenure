"use client";

import { ChevronsUpDownIcon } from "@solar-icons/react/linear/chevrons-up-down";
import { Logout2Icon as LogOutIcon } from "@solar-icons/react/linear/logout-2";
import { SettingsIcon } from "@solar-icons/react/linear/settings";
import { UserRoundedIcon as UserIcon } from "@solar-icons/react/linear/user-rounded";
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
import { useSignOut } from "@/lib/api/generated/identity/identity";
import { noteDemoSignOut } from "@/lib/demo-return";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";

// The person at the bottom of the sidebar (10-interface.md UI-52): "My profile", "Account
// settings" and "Sign out", which is confirmed with a plain ConfirmDialog (UI-29).
export function UserMenu() {
  const { user, organization } = useSession();
  const [confirming, setConfirming] = useState(false);
  // A full navigation drops every cached query of the person (WEB-23), so nothing is invalidated.
  // In the demo the sign-in page then shows who signed out and brings them back (DEMO-03).
  const signOut = useSignOut({
    mutation: {
      onSuccess: () => {
        if (organization.isDemo) {
          noteDemoSignOut(organization.demoPerson, user.email);
        }
        window.location.assign(organization.isDemo ? `${routes.signIn}?demo=1` : routes.signIn);
      },
    },
  });

  return (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <SidebarMenuButton
            tooltip={user.displayName}
            className="h-12 px-2 group-data-[collapsed=true]/sidebar-wrapper:px-1"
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
          className="w-(--radix-dropdown-menu-trigger-width)"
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
        pending={signOut.isPending}
        onConfirm={() => signOut.mutateAsync()}
      />
    </>
  );
}
