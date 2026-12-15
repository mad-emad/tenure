"use client";

import { AltArrowDownIcon } from "@solar-icons/react/linear/alt-arrow-down";
import Link from "next/link";
import { Collapsible } from "radix-ui";
import { useState } from "react";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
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
import type { NavIcon, NavLocation, SidebarEntry } from "@/lib/navigation";

// The icon of a row: linear at rest, bold for the current page or the folder that holds it.
function EntryIcon({ icon, active }: { icon: NavIcon; active: boolean }) {
  const Icon = active ? icon.bold : icon.linear;
  return <Icon aria-hidden />;
}

function useCloseOnPhone() {
  const { isMobile, setOpenMobile } = useSidebar();
  return () => {
    if (isMobile) {
      setOpenMobile(false);
    }
  };
}

function Folder({
  entry,
  location,
}: {
  entry: Extract<SidebarEntry, { kind: "folder" }>;
  location: NavLocation | null;
}) {
  const close = useCloseOnPhone();
  const { collapsed } = useSidebar();
  const holdsCurrent = entry.items.some((item) => item.href === location?.item.href);
  // A folder opens by itself when it holds the current page; the person may open others.
  const [open, setOpen] = useState(holdsCurrent);
  const [openedFor, setOpenedFor] = useState(location?.item.href);
  if (openedFor !== location?.item.href) {
    setOpenedFor(location?.item.href);
    if (holdsCurrent && !open) {
      setOpen(true);
    }
  }

  if (collapsed) {
    return <RailFolder entry={entry} location={location} holdsCurrent={holdsCurrent} />;
  }
  return (
    <Collapsible.Root asChild open={open} onOpenChange={setOpen}>
      <SidebarMenuItem>
        <Collapsible.Trigger asChild>
          {/* Open, the folder shows its current entry filled, so the folder itself is not. */}
          <SidebarMenuButton
            isActive={holdsCurrent}
            className="group/folder data-[active=true]:bg-transparent data-[active=true]:hover:bg-sidebar-accent"
          >
            <EntryIcon icon={entry.folder.icon} active={holdsCurrent} />
            <span className="flex-1">{entry.folder.label}</span>
            <AltArrowDownIcon
              aria-hidden
              className="ms-auto size-4! text-muted-foreground transition-transform duration-200 ease-out group-data-[state=open]/folder:rotate-180"
            />
          </SidebarMenuButton>
        </Collapsible.Trigger>
        <Collapsible.Content className="overflow-hidden data-[state=closed]:animate-collapsible-up data-[state=open]:animate-collapsible-down motion-reduce:animate-none">
          <SidebarMenuSub>
            {entry.items.map((item) => {
              const active = item.href === location?.item.href;
              return (
                <li key={item.href}>
                  <SidebarMenuSubButton isActive={active}>
                    <Link
                      href={item.href}
                      aria-current={active ? "page" : undefined}
                      onClick={close}
                    >
                      <span>{item.short ?? item.label}</span>
                    </Link>
                  </SidebarMenuSubButton>
                </li>
              );
            })}
          </SidebarMenuSub>
        </Collapsible.Content>
      </SidebarMenuItem>
    </Collapsible.Root>
  );
}

// A folder on the rail: its icon opens a menu of its entries beside the rail, because there is
// no room to open them under it. It is filled while it holds the current page.
function RailFolder({
  entry,
  location,
  holdsCurrent,
}: {
  entry: Extract<SidebarEntry, { kind: "folder" }>;
  location: NavLocation | null;
  holdsCurrent: boolean;
}) {
  return (
    <SidebarMenuItem>
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <SidebarMenuButton isActive={holdsCurrent} tooltip={entry.folder.label}>
            <EntryIcon icon={entry.folder.icon} active={holdsCurrent} />
            <span>{entry.folder.label}</span>
          </SidebarMenuButton>
        </DropdownMenuTrigger>
        <DropdownMenuContent side="right" align="start" sideOffset={12}>
          <DropdownMenuLabel>{entry.folder.label}</DropdownMenuLabel>
          {entry.items.map((item) => {
            const active = item.href === location?.item.href;
            return (
              <DropdownMenuItem key={item.href} asChild>
                <Link
                  href={item.href}
                  aria-current={active ? "page" : undefined}
                  className={active ? "font-semibold" : undefined}
                >
                  {item.short ?? item.label}
                </Link>
              </DropdownMenuItem>
            );
          })}
        </DropdownMenuContent>
      </DropdownMenu>
    </SidebarMenuItem>
  );
}

// One sidebar area (10-interface.md UI-51): entries that stand alone, and folders whose entries
// open under them. On phones the sheet closes when an entry is chosen.
export function NavGroup({
  label,
  entries,
  location,
}: {
  label: string | null;
  entries: SidebarEntry[];
  location: NavLocation | null;
}) {
  const close = useCloseOnPhone();
  const id = label === null ? undefined : `nav-${label.toLowerCase()}`;
  return (
    <SidebarGroup aria-labelledby={id} aria-label={label === null ? "Workspace" : undefined}>
      {label === null ? null : <SidebarGroupLabel id={id}>{label}</SidebarGroupLabel>}
      <SidebarMenu>
        {entries.map((entry) => {
          if (entry.kind === "folder") {
            return <Folder key={entry.folder.label} entry={entry} location={location} />;
          }
          const { item } = entry;
          const active = item.href === location?.item.href;
          return (
            <SidebarMenuItem key={item.href}>
              <SidebarMenuButton asChild isActive={active} tooltip={item.label}>
                <Link href={item.href} aria-current={active ? "page" : undefined} onClick={close}>
                  <EntryIcon icon={item.icon} active={active} />
                  <span>{item.label}</span>
                </Link>
              </SidebarMenuButton>
            </SidebarMenuItem>
          );
        })}
      </SidebarMenu>
    </SidebarGroup>
  );
}
