"use client";

import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import { ArrowRightIcon } from "@solar-icons/react/linear/arrow-right";
import type { Route } from "next";
import Link from "next/link";
import { type ComponentProps, type ReactNode, useState } from "react";
import { Card } from "@/components/ui/card";
import { linkClasses } from "@/components/ui/focus";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";
import { ErrorState } from "./error-state";

// The vertical rhythm of every card (10-interface.md UI-74): 16 px between the title block and
// each block of content (a panel, a list, a sub-section, the footer link), 16 px between the
// lines of a list, which a hairline splits, and 8 px between a sub-section's label and its list.
// A list pulls itself 8 px out at both ends, so its first and last lines keep the 16 px too.

// A foot link is one line of text tall, so the card's rhythm holds, with a 44 px tap area drawn
// around it (UI-15).
const footLink = cn(
  linkClasses,
  "relative inline-flex items-center gap-1 self-start text-sm text-primary after:absolute after:-inset-x-2 after:-inset-y-3",
);

/** The link at the foot of a card to the full screen it summarizes (UI-54). */
export function MoreLink({ href, label }: { href: Route; label: string }) {
  return (
    <Link href={href} className={cn(footLink, "mt-auto")}>
      {label}
      <ArrowRightIcon aria-hidden className="size-4 rtl:rotate-180" />
    </Link>
  );
}

/** A foot action that changes the card in place, such as "Show all 10"; it looks like `MoreLink`. */
export function MoreButton({
  children,
  ...props
}: { children: ReactNode } & Omit<ComponentProps<"button">, "className" | "type">) {
  return (
    <button type="button" className={footLink} {...props}>
      {children}
    </button>
  );
}

/** A list of one-line rows in a card: 16 px apart with a hairline between them. */
export function RowList({
  as: List = "ul",
  label,
  children,
}: {
  as?: "ul" | "ol" | "dl";
  /** The list's accessible name, when the card's title does not give it. */
  label?: string;
  children: ReactNode;
}) {
  return (
    <List aria-label={label} className="-my-2 flex flex-col divide-y text-sm">
      {children}
    </List>
  );
}

/** One row of a `RowList`: a name at the start and a value at the end, or the content given. */
export const rowClasses = "flex min-w-0 items-baseline justify-between gap-4 py-2";

/** A labelled part of a card, such as a shift's "History": a small label 8 px above its content. */
export function CardSection({ label, children }: { label: string; children: ReactNode }) {
  return (
    <section aria-label={label} className="flex flex-col gap-2">
      <h3 className="text-xs font-medium text-muted-foreground">{label}</h3>
      {children}
    </section>
  );
}

// The one titled card (10-interface.md section 5, UI-54): an `h2` title row, an optional
// description under it, the content, and the link to the full screen it summarizes. Pages,
// dashboards, the home and every rail build their cards from it. A card may lead its title with
// the icon of what it holds, in a 28 px tile on the page's colour: a mark to find the card by,
// so it is decorative and hidden from accessibility APIs (UI-17).
export function SectionCard({
  title,
  icon: Icon,
  description,
  link,
  action,
  arrived = false,
  className,
  children,
}: {
  title: ReactNode;
  /** The Solar icon of what the card holds, drawn before the title. */
  icon?: SolarIcon;
  description?: ReactNode;
  link?: { href: Route; label: string };
  /** A control or a quiet note at the end of the title row, such as a count. */
  action?: ReactNode;
  /** The content replaced a placeholder just now, so it fades in (see `useArrived`). */
  arrived?: boolean;
  className?: string;
  children: ReactNode;
}) {
  return (
    <Card className={className}>
      <div className="flex flex-col gap-1">
        {/* One row whether or not there is an action, so titles line up across cards: 24 px
            tall, or 28 px beside an icon tile. */}
        <div
          className={cn(
            "flex items-center justify-between gap-2",
            Icon === undefined ? "min-h-6" : "min-h-7",
          )}
        >
          <div className="flex min-w-0 items-center gap-2.5">
            {Icon === undefined ? null : (
              <span
                aria-hidden
                className="flex size-7 shrink-0 items-center justify-center rounded-md bg-background text-muted-foreground"
              >
                <Icon className="size-4" />
              </span>
            )}
            <h2 className="min-w-0 text-base font-semibold">{title}</h2>
          </div>
          {action}
        </div>
        {description === undefined ? null : (
          <p className="text-sm text-muted-foreground">{description}</p>
        )}
      </div>
      <div className={cn("flex min-w-0 flex-1 flex-col gap-4", arrived && arrive)}>{children}</div>
      {link === undefined ? null : <MoreLink {...link} />}
    </Card>
  );
}

// A titled part of a page outside any card (UI-10): an `h2` section title, an optional action at
// the end of its row and a description under it, then the content 16 px below.
export function PageSection({
  title,
  description,
  action,
  children,
}: {
  title: string;
  description?: ReactNode;
  action?: ReactNode;
  children: ReactNode;
}) {
  return (
    <section aria-label={title} className="flex flex-col gap-4">
      <div className="flex flex-col gap-1">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h2 className="text-lg font-semibold">{title}</h2>
          {action}
        </div>
        {description === undefined ? null : (
          <p className="text-sm text-muted-foreground">{description}</p>
        )}
      </div>
      {children}
    </section>
  );
}

/** A quiet note at the end of a card's title row: a count, a total. */
export function CardNote({ children }: { children: ReactNode }) {
  return <span className="text-sm text-muted-foreground tabular-nums">{children}</span>;
}

/** The grid of UI-54: one column below `md`, two from `md`, three from `xl`. */
export function CardGrid({ children }: { children: ReactNode }) {
  return <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-3">{children}</div>;
}

// Data that replaces a placeholder fades in over 200 ms, so the swap reads as one surface
// filling in rather than a jump; opacity only, so it is gentle enough for reduced motion too.
// Data already in the cache when the page opens is shown at once, with no fade.
const arrive = "animate-in fade-in-0 duration-200 ease-out";

/** True once data that was loading when the component mounted has arrived. */
export function useArrived(pending: boolean): boolean {
  const [startedPending] = useState(pending);
  return startedPending && !pending;
}

const widths = ["w-3/4", "w-1/2", "w-2/3", "w-3/5", "w-2/5"] as const;

// One line of words as a placeholder: a bar inside a box exactly as tall as the line it stands
// for (20 px for `text-sm`, 16 px for `text-xs`), so the content takes the same room.
export function LineSkeleton({
  size = "sm",
  className,
}: {
  size?: "sm" | "xs";
  className?: string;
}) {
  return (
    <span className={cn("flex items-center", size === "sm" ? "h-5" : "h-4")}>
      <Skeleton className={cn(size === "sm" ? "h-3" : "h-2.5", className)} />
    </span>
  );
}

/**
 * The placeholder of a card's list, row for row as the list draws them: hairlines between rows
 * 8 px above and below, and in each row a title over a detail line (`stacked`), or a name with
 * a value at the end (`pair`).
 */
export function RowsSkeleton({ rows, shape }: { rows: number; shape: "stacked" | "pair" }) {
  return (
    <div aria-hidden className="-my-2 flex flex-col divide-y">
      {widths.slice(0, rows).map((width) =>
        shape === "stacked" ? (
          <div key={width} className="flex flex-col gap-1 py-2">
            <LineSkeleton className={width} />
            <LineSkeleton size="xs" className="w-1/3" />
          </div>
        ) : (
          <div key={width} className="flex items-center justify-between gap-4 py-2">
            <span className="min-w-0 flex-1">
              <LineSkeleton className={cn(width, "max-w-40")} />
            </span>
            <LineSkeleton className="w-16" />
          </div>
        ),
      )}
    </div>
  );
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
  skeleton,
  children,
  ...card
}: {
  title: string;
  icon?: SolarIcon;
  link?: { href: Route; label: string };
  action?: ReactNode;
  query: CardQuery<T>;
  /** The placeholder, shaped like the content it stands for; three plain lines by default. */
  skeleton?: ReactNode;
  children: (data: T) => ReactNode;
}) {
  const arrived = useArrived(query.isPending);
  let body: ReactNode;
  if (query.isPending) {
    body = skeleton ?? <RowsSkeleton rows={3} shape="stacked" />;
  } else if (query.isError || query.data === undefined) {
    body = <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  } else {
    body = children(query.data);
  }
  return (
    <SectionCard arrived={arrived} {...card}>
      {body}
    </SectionCard>
  );
}
