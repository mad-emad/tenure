"use client";

import Link from "next/link";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { StatusBadge } from "@/components/shared/status-badge";
import { Skeleton } from "@/components/ui/skeleton";
import type { PagedResponseOfCorrectionListItem } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";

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
};

// A short list of corrections, each opening its record (ATT-57). The lists that use it hold only
// the latest few, so it does not page.
export function CorrectionLinks({ query, emptyTitle, showName = false }: CorrectionLinksProps) {
  if (query.isPending) {
    return <Skeleton className="h-24 w-full" />;
  }
  if (query.isError || query.data === undefined) {
    return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  }
  if (query.data.items.length === 0) {
    return <EmptyState title={emptyTitle} />;
  }
  return (
    <ul className="divide-y rounded-lg border">
      {query.data.items.map((c) => (
        <li key={c.id}>
          <Link
            href={routes.attendanceCorrection(c.id)}
            className="flex flex-col gap-1 px-4 py-3 outline-none hover:bg-accent focus-visible:ring-2 focus-visible:ring-ring sm:flex-row sm:items-center sm:justify-between"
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
}
