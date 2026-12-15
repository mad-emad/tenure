"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { type ReactNode, useMemo, useState, useSyncExternalStore } from "react";
import { CommandSearch, shortcutKeys } from "@/components/shared/command-search";
import { ThemeToggle } from "@/components/shared/theme-toggle";
import { Wordmark } from "@/components/shared/wordmark";
import {
  hiddenWhenCollapsed,
  hiddenWhenOpen,
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarToggle,
} from "@/components/ui/sidebar";
import { Kbd, KbdGroup } from "@/components/ui/kbd";
import { cn } from "@/lib/utils";
import { icon } from "@/lib/nav-icons";
import { locate, navigationFor, sidebarFor } from "@/lib/navigation";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { NavGroup } from "./nav-group";
import { UserMenu } from "./user-menu";

const subscribe = () => () => undefined;

// The product at the top of the sidebar: the Tenure mark and wordmark, linking home. The
// organization's own name and logo live on its About page, under Company. On the rail the word
// fades out and the mark alone fades in, centred in the 40 px row. The phone's sheet is drawn
// outside the rail's wrapper, so the collapsed state cannot hide the mark there: it never shows.
function ProductHeader() {
  return (
    <Link
      href={routes.home}
      aria-label="Tenure, home"
      className="relative flex h-12 items-center overflow-hidden rounded-md px-2.5 text-foreground outline-none focus-visible:ring-2 focus-visible:ring-sidebar-ring focus-visible:ring-inset"
    >
      <Wordmark signature className={cn("w-24 shrink-0 md:w-24", hiddenWhenCollapsed)} />
      <span
        aria-hidden
        className={cn(
          "absolute inset-0 flex items-center justify-center max-md:hidden",
          hiddenWhenOpen,
        )}
      >
        <Wordmark mark className="size-7" />
      </span>
    </Link>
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
    () => shortcutKeys(navigator.platform),
    () => "Ctrl K",
  );
  const sections = useMemo(() => navigationFor(capabilities), [capabilities]);
  const location = locate(pathname, sections);
  const areas = useMemo(() => sidebarFor(sections), [sections]);

  return (
    <Sidebar>
      <SidebarHeader>
        <ProductHeader />
        <SidebarToggle />
      </SidebarHeader>
      <SidebarContent>
        {areas.map((area) => (
          <NavGroup
            key={area.label ?? "workspace"}
            label={area.label}
            entries={area.entries}
            location={location}
          />
        ))}
      </SidebarContent>
      <SidebarFooter>
        <SidebarMenu>
          <SidebarMenuItem>
            <SidebarMenuButton tooltip="Search" onClick={() => setSearching(true)}>
              <icon.search.linear aria-hidden />
              <span>Search</span>
              <KbdGroup className="ms-auto">
                {shortcut.split(" ").map((key) => (
                  <Kbd key={key}>{key}</Kbd>
                ))}
              </KbdGroup>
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
