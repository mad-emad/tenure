"use client";

import type { Route } from "next";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { Badge } from "@/components/ui/badge";
import { tabListClasses, tabTriggerClasses } from "@/components/ui/tabs";
import { navigationFor } from "@/lib/navigation";
import { useSession } from "@/lib/session/session-provider";

const isInside = (pathname: string, href: string) =>
  pathname === href || pathname.startsWith(`${href}/`);

/** The longest of `hrefs` that `pathname` is inside: `/admin/leave/policies/1/edit` is Policies. */
function longestMatch(hrefs: string[], pathname: string): string | null {
  return hrefs
    .filter((href) => isInside(pathname, href))
    .reduce<string | null>(
      (best, href) => (best === null || href.length > best.length ? href : best),
      null,
    );
}

/**
 * The tabs this person may open of one navigation entry (UI-49): the entry `of`, or else the
 * entry whose tabs hold the current page.
 */
function useEntryTabs(of: Route | undefined, pathname: string) {
  const { capabilities } = useSession();
  const items = navigationFor(capabilities).flatMap((section) => section.items);
  if (of !== undefined) {
    return items.find((item) => item.href === of)?.tabs ?? [];
  }
  const owner = longestMatch(
    items.flatMap((item) => (item.tabs ?? []).map((tab) => tab.href)),
    pathname,
  );
  return items.find((item) => item.tabs?.some((tab) => tab.href === owner))?.tabs ?? [];
}

// The active tab's link scrolls itself into view when it mounts or becomes active.
function scrollIntoView(node: HTMLAnchorElement | null) {
  node?.scrollIntoView({ block: "nearest", inline: "nearest" });
}

const noCounts: Partial<Record<string, number>> = {};

// Tabs that are sibling pages of the route table (10-interface.md section 5), for example
// `/admin/leave`, `/admin/leave/policies` and `/admin/leave/balances`. The active tab is scrolled
// into view when the strip does not fit (UI-62).
export function RouteTabs({
  of,
  counts = noCounts,
}: {
  /** The navigation entry whose tabs to show; by default the one holding the current page. */
  of?: Route;
  counts?: Partial<Record<string, number>>;
}) {
  const pathname = usePathname();
  const tabs = useEntryTabs(of, pathname);
  if (tabs.length < 2) {
    return null;
  }
  const activeHref = longestMatch(
    tabs.map((tab) => tab.href),
    pathname,
  );
  return (
    <nav aria-label="Sections" data-print="hide" className="min-w-0">
      <div className={tabListClasses}>
        {tabs.map((tab) => {
          const active = tab.href === activeHref;
          const count = counts[tab.href];
          return (
            <Link
              key={tab.href}
              href={tab.href}
              ref={active ? scrollIntoView : undefined}
              aria-current={active ? "page" : undefined}
              className={tabTriggerClasses}
            >
              {tab.label}
              {count === undefined ? null : <Badge variant="secondary">{count}</Badge>}
            </Link>
          );
        })}
      </div>
    </nav>
  );
}
