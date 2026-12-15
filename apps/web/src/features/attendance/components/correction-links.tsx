"use client";

import { ClipboardCheckIcon } from "@solar-icons/react/linear/clipboard-check";
import Link from "next/link";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { StatusBadge } from "@/components/shared/status-badge";
import { Skeleton } from "@/components/ui/skeleton";
import { Card } from "@/components/ui/card";
import type { PagedResponseOfCorrectionListItem } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";

type CorrectionLinksProps = {
  query: {
    data: PagedResponseOfCorrectionListItem | undefined;
    isPending: boolean;
    isError: boolean;
    error: unknown;
    refetch: () => unknown;
  };
  emptyTitle: string;
  /** Shows whose correction it is: on the team list, not on the person's own. */
  showName?: boolean;
  /** `rows` draws the list without its own card, for a list placed inside a card. */
  variant?: "card" | "rows";
};

// A short list of corrections, each opening its record (ATT-57). The lists that use it hold only
// the latest few, so it does not page.
export function CorrectionLinks({
  query,
  emptyTitle,
  showName = false,
  variant = "card",
}: CorrectionLinksProps) {
  const rows = variant === "rows";
  if (query.isPending) {
    return <Skeleton className="h-24 w-full" />;
  }
  if (query.isError || query.data === undefined) {
    return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  }
  if (query.data.items.length === 0) {
    return <EmptyState icon={ClipboardCheckIcon} title={emptyTitle} />;
  }
  const list = (
    <ul className={cn("divide-y", rows && "-m-2")}>
      {query.data.items.map((c) => (
        <li key={c.id}>
          <Link
            href={routes.attendanceCorrection(c.id)}
            className={cn(
              "flex gap-1 outline-none hover:bg-accent focus-visible:ring-2 focus-visible:ring-ring",
              rows
                ? "flex-row items-center justify-between gap-3 rounded-md p-2"
                : "flex-col px-4 py-3 sm:flex-row sm:items-center sm:justify-between",
            )}
          >
            <span className="flex min-w-0 flex-col">
              <span className="font-medium">
                {showName ? `${c.employee.name}, ` : null}
                <DateText value={c.date} />
              </span>
              <span className="truncate text-sm text-muted-foreground">{c.reason}</span>
              {c.employmentEndsOn === null ? null : (
                <span className="text-sm text-muted-foreground">
                  Employment ends on <DateText value={c.employmentEndsOn} />
                </span>
              )}
            </span>
            <StatusBadge status={c.status} />
          </Link>
        </li>
      ))}
    </ul>
  );
  return rows ? list : <Card flush>{list}</Card>;
}
