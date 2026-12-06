"use client";

import { EllipsisIcon } from "lucide-react";
import type { Route } from "next";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { Fragment, useMemo } from "react";
import {
  Breadcrumb,
  BreadcrumbItem,
  BreadcrumbList,
  BreadcrumbPage,
  BreadcrumbSeparator,
} from "@/components/ui/breadcrumb";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { IconButton } from "@/components/ui/icon-button";
import { type NavLocation, locate, navigationFor } from "@/lib/navigation";
import { useSession } from "@/lib/session/session-provider";

export type Crumb = { label: string; href: Route | null };

/** The trail of a location: group, entry, tab; the last one is the current page. */
export function crumbsFor(location: NavLocation | null, pathname: string): Crumb[] {
  if (location === null) {
    return [];
  }
  const crumbs: Crumb[] = [
    { label: location.section.label, href: null },
    { label: location.item.label, href: location.item.href },
  ];
  if (location.tab !== null) {
    crumbs.push({ label: location.tab.label, href: location.tab.href });
  }
  const last = crumbs.at(-1);
  if (last !== undefined && last.href === pathname) {
    last.href = null;
  }
  return crumbs;
}

function CrumbLink({ crumb, current }: { crumb: Crumb; current: boolean }) {
  if (current || crumb.href === null) {
    return current ? <BreadcrumbPage>{crumb.label}</BreadcrumbPage> : <span>{crumb.label}</span>;
  }
  return (
    <Link href={crumb.href} className="transition-colors hover:text-foreground">
      {crumb.label}
    </Link>
  );
}

// The app header's breadcrumbs, from the navigation registry (UI-49, UI-53). Below `md` the
// middle items collapse into an ellipsis menu.
export function Breadcrumbs() {
  const { capabilities } = useSession();
  const pathname = usePathname();
  const sections = useMemo(() => navigationFor(capabilities), [capabilities]);
  const crumbs = crumbsFor(locate(pathname, sections), pathname);
  if (crumbs.length === 0) {
    return null;
  }
  const middle = crumbs.slice(1, -1);
  const lastIndex = crumbs.length - 1;
  return (
    <Breadcrumb className="min-w-0">
      <BreadcrumbList className="flex-nowrap">
        {crumbs.map((crumb, index) => {
          const hiddenOnPhones = index > 0 && index < lastIndex;
          return (
            <Fragment key={crumb.label}>
              {index > 0 ? (
                <BreadcrumbSeparator
                  className={hiddenOnPhones ? "hidden md:list-item" : undefined}
                />
              ) : null}
              {index === 1 && middle.length > 0 ? <CollapsedCrumbs crumbs={middle} /> : null}
              <BreadcrumbItem className={hiddenOnPhones ? "hidden md:inline-flex" : undefined}>
                <CrumbLink crumb={crumb} current={index === lastIndex} />
              </BreadcrumbItem>
            </Fragment>
          );
        })}
      </BreadcrumbList>
    </Breadcrumb>
  );
}

// The middle of the trail on phones: one ellipsis menu.
function CollapsedCrumbs({ crumbs }: { crumbs: Crumb[] }) {
  return (
    <>
      <BreadcrumbItem className="md:hidden">
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <IconButton label="Show the path" size="xs" tooltip={false}>
              <EllipsisIcon aria-hidden />
            </IconButton>
          </DropdownMenuTrigger>
          <DropdownMenuContent align="start">
            {crumbs.map((crumb) =>
              crumb.href === null ? null : (
                <DropdownMenuItem key={crumb.label} asChild>
                  <Link href={crumb.href}>{crumb.label}</Link>
                </DropdownMenuItem>
              ),
            )}
          </DropdownMenuContent>
        </DropdownMenu>
      </BreadcrumbItem>
      <BreadcrumbSeparator className="md:hidden" />
    </>
  );
}
