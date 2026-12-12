"use client";

import { ArrowRightIcon } from "lucide-react";
import type { Route } from "next";
import Link from "next/link";
import type { ReactNode } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { Card } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";

// A card of the dashboard, the employee home or My team (10-interface.md UI-54): an `h2` title,
// its content, and the link to the full screen it summarizes.
export function SectionCard({
  title,
  link,
  action,
  className,
  children,
}: {
  title: string;
  link?: { href: Route; label: string };
  /** A control at the end of the title row, such as a count. */
  action?: ReactNode;
  className?: string;
  children: ReactNode;
}) {
  return (
    <Card className={cn("gap-4 p-4 md:p-6", className)}>
      <div className="flex items-center justify-between gap-2">
        <h2 className="text-base leading-none font-semibold tracking-tight">{title}</h2>
        {action}
      </div>
      <div className="flex min-w-0 flex-1 flex-col">{children}</div>
      {link === undefined ? null : (
        <Link
          href={link.href}
          className="inline-flex items-center gap-1 self-start rounded-sm text-sm font-medium text-primary outline-none hover:underline focus-visible:ring-2 focus-visible:ring-ring"
        >
          {link.label}
          <ArrowRightIcon aria-hidden className="size-4 rtl:rotate-180" />
        </Link>
      )}
    </Card>
  );
}

/** The grid of UI-54: one column below `md`, two from `md`, three from `xl`. */
export function CardGrid({ children }: { children: ReactNode }) {
  return <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-3">{children}</div>;
}

type CardQuery<T> = {
  data: T | undefined;
  isPending: boolean;
  isError: boolean;
  error: unknown;
  refetch: () => unknown;
};

/**
 * A card fed by its own query: a skeleton while it loads, the inline error with "Try again"
 * when it fails, and its content once loaded, so one slow card never blanks the page.
 */
export function QuerySection<T>({
  query,
  children,
  ...card
}: {
  title: string;
  link?: { href: Route; label: string };
  query: CardQuery<T>;
  children: (data: T) => ReactNode;
}) {
  let body: ReactNode;
  if (query.isPending) {
    body = (
      <div className="flex flex-col gap-2">
        <Skeleton className="h-5 w-3/4" />
        <Skeleton className="h-5 w-1/2" />
        <Skeleton className="h-5 w-2/3" />
      </div>
    );
  } else if (query.isError || query.data === undefined) {
    body = <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  } else {
    body = children(query.data);
  }
  return <SectionCard {...card}>{body}</SectionCard>;
}
