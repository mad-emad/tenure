"use client";

import { CakeIcon } from "@solar-icons/react/linear/cake";
import { MedalRibbonIcon } from "@solar-icons/react/linear/medal-ribbon";
import type { Route } from "next";
import Link from "next/link";
import { Avatar } from "@/components/shared/avatar";
import { DateText, Duration } from "@/components/shared/format";
import { tagBackgrounds } from "@/components/shared/tag-dot";
import { focusRing, linkClasses } from "@/components/ui/focus";
import type { ListAnnouncementsItem, RequestSummary } from "@/lib/api/generated/model";
import { toDisplay } from "@/components/shared/mention-text";
import { formatDayMonth } from "@/lib/format";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";
import { requestHref, requestKindText } from "../../dashboard-display";
import { type BalanceRow, type Occasion, whenText } from "../../home-model";

// Rows more than one home design uses: the person's waiting requests, the newest announcements,
// what is coming up and the leave that can be booked. Each design sets them in its own frame.

export function RequestRows({ requests }: { requests: RequestSummary[] }) {
  return (
    <ul className="flex flex-col divide-y">
      {requests.map((request) => (
        <li key={request.id} className="flex flex-col gap-0.5 py-2.5 text-sm first:pt-0 last:pb-0">
          <Link
            href={requestHref(request.kind, request.id)}
            className={cn(linkClasses, "truncate")}
          >
            {request.title}
          </Link>
          <span className="text-xs text-muted-foreground">
            {requestKindText(request.kind)}, sent{" "}
            <DateText value={request.submittedAt} show="relative" />
          </span>
        </li>
      ))}
    </ul>
  );
}

export function AnnouncementRows({ items }: { items: ListAnnouncementsItem[] }) {
  return (
    <ul className="flex flex-col divide-y">
      {items.map((item) => (
        <li key={item.id} className="flex flex-col gap-0.5 py-2.5 text-sm first:pt-0 last:pb-0">
          <Link href={routes.announcement(item.id)} className={cn(linkClasses, "truncate")}>
            {item.title}
          </Link>
          <span className="text-xs text-muted-foreground">
            {item.authorName}, <DateText value={item.createdAt} show="relative" />
          </span>
        </li>
      ))}
    </ul>
  );
}

const occasionWords: Record<Occasion["kind"], string> = {
  holiday: "Holiday",
  birthday: "Birthday",
  workAnniversary: "Work anniversary",
};

/** "Birthday, tomorrow" or "Holiday, in 12 days": the occasion and how far off it is. */
export function occasionText(entry: Occasion): string {
  return `${occasionWords[entry.kind]}, ${whenText(entry.days)}`;
}

/** The day as a small calendar leaf: the day's number over the month. */
export function DateLeaf({ date, className }: { date: string; className?: string }) {
  const [month = "", day = ""] = formatDayMonth(
    Number(date.slice(5, 7)),
    Number(date.slice(8, 10)),
  ).split(" ");
  return (
    <span
      aria-hidden
      className={cn(
        "flex size-10 shrink-0 flex-col items-center justify-center rounded-md bg-background leading-none",
        className,
      )}
    >
      <span className="text-sm font-semibold tabular-nums">{day}</span>
      <span className="mt-0.5 text-[0.625rem] text-muted-foreground">{month}</span>
    </span>
  );
}

export function OccasionRows({ items, leaf }: { items: Occasion[]; leaf?: string }) {
  return (
    <ul className="flex flex-col gap-3">
      {items.map((entry) => (
        <li key={entry.key} className="flex items-center gap-3 text-sm">
          <DateLeaf date={entry.date} className={leaf} />
          <span className="flex min-w-0 flex-1 flex-col">
            {entry.person === null ? (
              <span className="truncate font-medium">{entry.title}</span>
            ) : (
              <Link
                href={routes.person(entry.person.employeeId)}
                className={cn(linkClasses, "truncate")}
              >
                {entry.title}
              </Link>
            )}
            <span className="truncate text-xs text-muted-foreground">{occasionText(entry)}</span>
          </span>
          {entry.person === null ? null : (
            <Avatar
              name={entry.person.name}
              pictureUrl={entry.person.pictureUrl}
              size={32}
              decorative
            />
          )}
        </li>
      ))}
    </ul>
  );
}

/** The mark of a celebration's kind, for a design that shows people rather than dates. */
export function OccasionIcon({ kind, className }: { kind: Occasion["kind"]; className?: string }) {
  return kind === "birthday" ? (
    <CakeIcon aria-hidden className={className} />
  ) : (
    <MedalRibbonIcon aria-hidden className={className} />
  );
}

/** Each policy's days to book now, over a bar of how much of the year's days is still free. */
export function BalanceBars({ rows, track }: { rows: BalanceRow[]; track?: string }) {
  return (
    <dl className="flex flex-col gap-4">
      {rows.map((row) => (
        <div key={row.id} className="flex flex-col gap-1.5 text-sm">
          <div className="flex items-baseline justify-between gap-4">
            <dt className="min-w-0 truncate">{row.name}</dt>
            <dd className="font-medium">
              <Duration days={row.available} />
            </dd>
          </div>
          <span
            aria-hidden
            className={cn("h-1.5 overflow-hidden rounded-full", track ?? "bg-muted")}
          >
            <span
              className={cn("block h-full rounded-full", tagBackgrounds[row.color])}
              style={{ width: `${String(Math.round((row.share ?? 1) * 100))}%` }}
            />
          </span>
        </div>
      ))}
    </dl>
  );
}

/** A count that opens the list where the person acts (DASH-25). */
export function CountLink({
  href,
  count,
  label,
  className,
}: {
  href: Route;
  count: number;
  label: string;
  className?: string;
}) {
  return (
    <Link
      href={href}
      className={cn(
        "flex items-center gap-3 rounded-lg text-sm font-medium transition-colors duration-150 ease-out",
        focusRing,
        className,
      )}
    >
      <span className="flex size-8 shrink-0 items-center justify-center rounded-md bg-foreground text-sm font-semibold text-background tabular-nums">
        {count}
      </span>
      <span className="min-w-0 flex-1 truncate">{label}</span>
    </Link>
  );
}

/** An announcement's text as people read it: each mention as `@Full Name` (X-83). */
export function announcementText(item: ListAnnouncementsItem): string {
  const names = Object.fromEntries(item.mentions.map((person) => [person.id, person.name]));
  return toDisplay(item.body, names).text;
}
