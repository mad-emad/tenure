"use client";

import { SearchIcon } from "lucide-react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { type ReactNode, useMemo, useState, useSyncExternalStore } from "react";
import { CommandSearch, shortcutLabel } from "@/components/shared/command-search";
import { ThemeToggle } from "@/components/shared/theme-toggle";
import { Wordmark } from "@/components/shared/wordmark";
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
} from "@/components/ui/sidebar";
import { locate, navigationFor } from "@/lib/navigation";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { NavGroup } from "./nav-group";
import { UserMenu } from "./user-menu";

const subscribe = () => () => undefined;

// The organization at the top of the sidebar (UI-52): its logo or initial, its name and the
// wordmark line, linking to About.
function OrganizationHeader() {
  const { organization } = useSession();
  return (
    <SidebarMenu>
      <SidebarMenuItem>
        <SidebarMenuButton
          asChild
          tooltip={organization.name}
          className="h-12 group-data-[collapsible=icon]:p-0"
        >
          <Link href={routes.about}>
            <span className="flex size-8 shrink-0 items-center justify-center overflow-hidden rounded-md bg-muted text-sm font-semibold text-foreground">
              {organization.logoUrl === null ? (
                organization.name.trim().charAt(0).toUpperCase()
              ) : (
                <img
                  src={organization.logoUrl}
                  alt=""
                  width={32}
                  height={32}
                  className="size-full object-cover"
                />
              )}
            </span>
            <span className="flex min-w-0 flex-col leading-tight">
              <span className="truncate text-sm font-semibold text-foreground">
                {organization.name}
              </span>
              <Wordmark className="text-xs font-normal text-muted-foreground" />
            </span>
          </Link>
        </SidebarMenuButton>
      </SidebarMenuItem>
    </SidebarMenu>
  );
}

// The shell's sidebar (10-interface.md UI-51, UI-52): the groups the person may use, then the
// footer with search, notifications, the theme toggle and the user menu. The bell and the
// people search are slots filled by the signed-in layout (05-architecture.md WEB-33).
export function AppSidebar({
  notificationBell,
  peopleSearch,
}: {
  notificationBell: ReactNode;
  peopleSearch: ReactNode;
}) {
  const { capabilities } = useSession();
  const pathname = usePathname();
  const [searching, setSearching] = useState(false);
  const shortcut = useSyncExternalStore(
    subscribe,
    () => shortcutLabel(navigator.platform),
    () => "Ctrl K",
  );
  const sections = useMemo(() => navigationFor(capabilities), [capabilities]);
  const location = locate(pathname, sections);

  return (
    <Sidebar>
      <SidebarHeader>
        <OrganizationHeader />
      </SidebarHeader>
      <SidebarContent>
        {sections.map((section) => (
          <NavGroup
            key={`${section.area}-${section.label}`}
            section={section}
            location={location}
          />
        ))}
      </SidebarContent>
      <SidebarFooter>
        <SidebarMenu>
          <SidebarMenuItem>
            <SidebarMenuButton tooltip={`Search (${shortcut})`} onClick={() => setSearching(true)}>
              <SearchIcon aria-hidden />
              <span>Search</span>
              <kbd className="ms-auto text-xs text-muted-foreground">{shortcut}</kbd>
            </SidebarMenuButton>
          </SidebarMenuItem>
          <SidebarMenuItem>{notificationBell}</SidebarMenuItem>
          <SidebarMenuItem>
            <ThemeToggle variant="sidebar" />
          </SidebarMenuItem>
          <SidebarMenuItem>
            <UserMenu />
          </SidebarMenuItem>
        </SidebarMenu>
      </SidebarFooter>
      <CommandSearch open={searching} onOpenChange={setSearching} people={peopleSearch} />
    </Sidebar>
  );
}
