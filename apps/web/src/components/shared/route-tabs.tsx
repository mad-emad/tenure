"use client";

import type { Route } from "next";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { Badge } from "@/components/ui/badge";
import { tabListClasses, tabTriggerClasses } from "@/components/ui/tabs";
import { navigationFor } from "@/lib/navigation";
import { useSession } from "@/lib/session/session-provider";

/** The tabs of one navigation entry that this person may open, from the registry (UI-49). */
function useEntryTabs(of: Route) {
  const { capabilities } = useSession();
  return (
    navigationFor(capabilities)
      .flatMap((section) => section.items)
      .find((item) => item.href === of)?.tabs ?? []
  );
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
  of: Route;
  counts?: Partial<Record<string, number>>;
}) {
  const tabs = useEntryTabs(of);
  const pathname = usePathname();
  if (tabs.length < 2) {
    return null;
  }
  // The longest tab path the current path is inside: `/admin/leave/policies/1/edit` is Policies.
  const activeHref = tabs
    .map((tab) => tab.href)
    .filter((href) => pathname === href || pathname.startsWith(`${href}/`))
    .reduce<string | null>(
      (best, href) => (best === null || href.length > best.length ? href : best),
      null,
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
