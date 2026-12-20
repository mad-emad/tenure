"use client";

import { AddIcon } from "@solar-icons/react/linear/add";
import { HandMoneyIcon } from "@solar-icons/react/linear/hand-money";
import { useState } from "react";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { FeedPagination } from "@/components/shared/feed-pagination";
import { Money } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { StatusBadge } from "@/components/shared/status-badge";
import { Tabs } from "@/components/shared/url-tabs";
import { Button } from "@/components/ui/button";
import { Card, CardLink } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { useListMyLoans } from "@/lib/api/generated/compensation/compensation";
import type { LoanListItem } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { loanStatusTabs, loanStatuses } from "../labels";
import { LoanFormDialog } from "./loan-form-dialog";
import { LoanTrack } from "./loan-track";

/** One loan across on a phone and a tablet, two from `xl`, where a track still has its room. */
const grid = "grid grid-cols-1 gap-4 xl:grid-cols-2";

/** Status tabs earn their place only once the loans no longer read at a glance. */
const tabsFrom = 4;

// One loan as a card that opens it: what it is and how much, its status, and how far it has come.
function LoanCard({ loan }: { loan: LoanListItem }) {
  return (
    <li className="min-w-0">
      <CardLink href={routes.loan(loan.id)} className="gap-6">
        <div className="flex items-start justify-between gap-4">
          <div className="flex min-w-0 flex-col gap-1">
            <span className="truncate text-sm text-muted-foreground">{loan.loanTypeName}</span>
            <span className="text-2xl font-semibold">
              <Money amount={loan.amount} />
            </span>
          </div>
          <StatusBadge status={loanStatuses[loan.status]} />
        </div>
        <LoanTrack loan={loan} />
      </CardLink>
    </li>
  );
}

function CardsSkeleton() {
  return (
    <div aria-hidden className={grid}>
      {["a", "b"].map((key) => (
        <Skeleton key={key} className="h-44 rounded-xl" />
      ))}
    </div>
  );
}

// The signed-in person's own loan requests (LOAN-10, LOAN-20), newest first. A person has a few
// loans at most, so each is a card that shows its whole course and not a row of a table.
export function MyLoansPage() {
  const table = useTableState({ defaultSort: "-submittedAt", filters: { status: {} } });
  const loans = useListMyLoans(table.params);
  const [requesting, setRequesting] = useState(false);
  const status = table.filters["status"];
  const total = loans.data?.total ?? 0;

  const requestButton = (
    <Button onClick={() => setRequesting(true)}>
      <AddIcon aria-hidden />
      Request loan
    </Button>
  );

  return (
    <Page busy={loans.isPending}>
      <PageHeader title="My loans" actions={requestButton} />
      <div className="flex flex-col gap-4">
        {typeof status === "string" || total >= tabsFrom ? (
          <Tabs
            label="Status"
            tabs={loanStatusTabs}
            value={typeof status === "string" ? status : "all"}
            onValueChange={(value) => table.setFilter("status", value === "all" ? null : value)}
          />
        ) : null}
        {loans.isPending ? (
          <CardsSkeleton />
        ) : loans.isError ? (
          <ErrorState error={loans.error} onRetry={() => void loans.refetch()} />
        ) : total === 0 ? (
          <Card>
            {table.narrowed ? (
              <EmptyState
                variant="no-results"
                title="No loans have this status."
                onClearFilters={table.clearFilters}
              />
            ) : (
              <EmptyState
                icon={HandMoneyIcon}
                title="You have no loan requests yet."
                action={requestButton}
              />
            )}
          </Card>
        ) : (
          <ul aria-label="Loans" className={grid}>
            {loans.data.items.map((loan) => (
              <LoanCard key={loan.id} loan={loan} />
            ))}
          </ul>
        )}
        {/* Only with a total: a pager drawn during a load would clamp the page back to 1. */}
        {loans.data ? (
          <FeedPagination
            page={table.page}
            pageSize={table.pageSize}
            total={total}
            onPageChange={table.setPage}
          />
        ) : null}
      </div>
      {requesting && <LoanFormDialog onClose={() => setRequesting(false)} />}
    </Page>
  );
}
