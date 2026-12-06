"use client";

import Link from "next/link";
import {
  SidebarGroup,
  SidebarGroupLabel,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarMenuSub,
  SidebarMenuSubButton,
  useSidebar,
} from "@/components/ui/sidebar";
import type { NavLocation, NavSection } from "@/lib/navigation";

// One sidebar group (10-interface.md UI-51): its entries, and the active entry's tabs as
// sub-entries. On phones the sheet closes when an entry is chosen.
export function NavGroup({
  section,
  location,
}: {
  section: NavSection;
  location: NavLocation | null;
}) {
  const { isMobile, setOpenMobile } = useSidebar();
  const close = () => {
    if (isMobile) {
      setOpenMobile(false);
    }
  };
  return (
    <SidebarGroup aria-labelledby={`nav-${section.area}-${section.label}`}>
      <SidebarGroupLabel id={`nav-${section.area}-${section.label}`}>
        {section.label}
      </SidebarGroupLabel>
      <SidebarMenu>
        {section.items.map((item) => {
          const active = location !== null && location.item.href === item.href;
          const activeTab = active ? location.tab : null;
          const tabs = active ? (item.tabs ?? []) : [];
          return (
            <SidebarMenuItem key={item.href}>
              <SidebarMenuButton
                asChild
                isActive={active && activeTab === null}
                tooltip={item.label}
              >
                <Link href={item.href} aria-current={active ? "page" : undefined} onClick={close}>
                  <item.icon aria-hidden />
                  <span>{item.label}</span>
                </Link>
              </SidebarMenuButton>
              {tabs.length > 1 ? (
                <SidebarMenuSub>
                  {tabs.map((entry) => (
                    <li key={entry.href}>
                      <SidebarMenuSubButton
                        isActive={
                          activeTab === null
                            ? entry.href === item.href
                            : activeTab.href === entry.href
                        }
                      >
                        <Link href={entry.href} onClick={close}>
                          <span>{entry.label}</span>
                        </Link>
                      </SidebarMenuSubButton>
                    </li>
                  ))}
                </SidebarMenuSub>
              ) : null}
            </SidebarMenuItem>
          );
        })}
      </SidebarMenu>
    </SidebarGroup>
  );
}
