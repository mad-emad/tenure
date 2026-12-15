"use client";

import type { Route } from "next";
import { useRouter } from "next/navigation";
import { createContext, type ReactNode, useContext, useEffect, useMemo, useState } from "react";
import {
  Command,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
} from "@/components/ui/command";
import { CloseIcon } from "@solar-icons/react/linear/close";
import { IconButton } from "@/components/ui/icon-button";
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogTitle,
} from "@/components/ui/dialog";
import { type NavSection, navigationFor } from "@/lib/navigation";
import { useSession } from "@/lib/session/session-provider";

type CommandSearchContextValue = {
  /** What the person has typed. */
  query: string;
  /** Closes the search and opens a page. */
  go: (href: Route) => void;
};

const CommandSearchContext = createContext<CommandSearchContextValue | null>(null);

/**
 * For the people part of the search (`features/people`, WEB-33): the query and navigation.
 * @public
 */
export function useCommandSearch(): CommandSearchContextValue {
  const value = useContext(CommandSearchContext);
  if (value === null) {
    throw new Error("useCommandSearch must be used inside CommandSearch.");
  }
  return value;
}

/** A group's pages and their tabs, as search entries. */
function PageResults({ section, go }: { section: NavSection; go: (href: Route) => void }) {
  const entries = section.items.flatMap((item) => [
    { label: item.label, href: item.href, icon: item.icon.linear },
    ...(item.tabs ?? [])
      .filter((entry) => entry.href !== item.href)
      .map((entry) => ({
        label: `${item.label}: ${entry.label}`,
        href: entry.href,
        icon: item.icon.linear,
      })),
  ]);
  return (
    <CommandGroup heading={section.label}>
      {entries.map(({ label, href, icon: Icon }) => (
        <CommandItem key={href} value={`${section.label} ${label}`} onSelect={() => go(href)}>
          <Icon aria-hidden />
          {label}
        </CommandItem>
      ))}
    </CommandGroup>
  );
}

/** Ctrl K / Cmd K: the platform's shortcut keys, in order (10-interface.md UI-52). */
export function shortcutKeys(platform: string): string {
  return /mac|iphone|ipad/i.test(platform) ? "⌘ K" : "Ctrl K";
}

// Search over the pages the person may open, from the navigation registry, and people through
// the slot the signed-in layout fills (05-architecture.md WEB-09, WEB-33). No route of its own.
export function CommandSearch({
  open,
  onOpenChange,
  people,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  people: ReactNode;
}) {
  const session = useSession();
  const router = useRouter();
  const [query, setQuery] = useState("");
  const sections = useMemo(() => navigationFor(session.capabilities), [session.capabilities]);

  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      if (event.key.toLowerCase() === "k" && (event.metaKey || event.ctrlKey)) {
        event.preventDefault();
        onOpenChange(!open);
      }
    }
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [open, onOpenChange]);

  const context = useMemo(
    () => ({
      query,
      go: (href: Route) => {
        onOpenChange(false);
        setQuery("");
        router.push(href);
      },
    }),
    [query, onOpenChange, router],
  );

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      {/* Rows as the sidebar's (UI-52). */}
      <DialogContent size="command" instant closeButton={false}>
        <DialogTitle className="sr-only">Search</DialogTitle>
        <DialogDescription className="sr-only">Search pages and people.</DialogDescription>
        <CommandSearchContext value={context}>
          <Command>
            <CommandInput
              placeholder="Search pages and people"
              value={query}
              onValueChange={setQuery}
              end={<CloseSearch />}
            />
            <CommandList>
              <CommandEmpty>Nothing found.</CommandEmpty>
              {sections.map((section) => (
                <PageResults key={section.label} section={section} go={context.go} />
              ))}
              {people}
            </CommandList>
          </Command>
        </CommandSearchContext>
      </DialogContent>
    </Dialog>
  );
}

// Closes the search; Esc does the same from the keyboard.
function CloseSearch() {
  return (
    <DialogClose asChild>
      <IconButton label="Close" tooltip={false} className="-me-2.5 text-muted-foreground">
        <CloseIcon aria-hidden className="size-5" />
      </IconButton>
    </DialogClose>
  );
}
