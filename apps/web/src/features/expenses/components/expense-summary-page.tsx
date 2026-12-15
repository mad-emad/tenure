"use client";

import { CalendarSearchIcon } from "@solar-icons/react/linear/calendar-search";
import { WalletIcon } from "@solar-icons/react/linear/wallet";
import { useState } from "react";
import { DatePicker } from "@/components/shared/date-fields";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { DateText, Money } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { CardSkeleton } from "@/components/shared/skeletons";
import { StatCard } from "@/components/shared/stat-card";
import { StatusBadge } from "@/components/shared/status-badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { useGetExpenseSummary } from "@/lib/api/generated/expenses/expenses";
import type { GetExpenseSummaryParams, GetExpenseSummaryResponse } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";

function Summary({ data }: { data: GetExpenseSummaryResponse }) {
  return (
    <div className="grid gap-4">
      <p className="text-sm text-muted-foreground">
        <DateText value={data.from} show="range" end={data.to} />
      </p>
      <div className="grid gap-3 sm:grid-cols-3">
        <StatCard caption="Paid requests" value={data.paidRequests} />
        <StatCard caption="Paid amount" value={<Money amount={data.paidAmount} />} />
        <StatCard caption="Waiting now" value={data.waitingRequests} />
      </div>
      <div className="grid gap-4 lg:grid-cols-2">
        <Card>
          <h2 className="font-semibold">Paid amount by category</h2>
          {data.paidByCategory.length === 0 ? (
            <EmptyState icon={WalletIcon} title="No payments in this range." />
          ) : (
            <dl className="grid gap-2">
              {data.paidByCategory.map((row) => (
                <div className="flex justify-between gap-4" key={row.categoryId}>
                  <dt className="min-w-0 break-words">{row.name}</dt>
                  <dd>
                    <Money amount={row.amount} />
                  </dd>
                </div>
              ))}
            </dl>
          )}
        </Card>
        <Card>
          <h2 className="font-semibold">Requests by status</h2>
          <dl className="grid gap-2">
            {data.requestsByStatus.map((row) => (
              <div className="flex justify-between gap-4" key={row.status}>
                <dt>
                  <StatusBadge status={row.status} />
                </dt>
                <dd className="tabular-nums">{row.count}</dd>
              </div>
            ))}
          </dl>
        </Card>
      </div>
      <Card>
        <h2 className="font-semibold">Paid per month</h2>
        <dl className="grid gap-x-6 gap-y-2 sm:grid-cols-2">
          {data.paidPerMonth.map((row) => {
            const month = `${row.year}-${String(row.month).padStart(2, "0")}`;
            return (
              <div className="flex justify-between gap-4" key={month}>
                <dt>
                  <DateText value={month} show="month" />
                </dt>
                <dd>
                  <Money amount={row.amount} />
                </dd>
              </div>
            );
          })}
        </dl>
      </Card>
    </div>
  );
}

export function ExpenseSummaryPage() {
  const { organization } = useSession();
  const [range, setRange] = useState<GetExpenseSummaryParams>({});
  const [from, setFrom] = useState<string | null>(null);
  const [to, setTo] = useState<string | null>(null);
  const summary = useGetExpenseSummary(range);
  return (
    <Page>
      <PageHeader
        title="Expense summary"
        description={`All amounts in ${organization.currency}.`}
        tabs={<RouteTabs of={routes.admin.expenses} />}
      />
      <form
        className="flex flex-wrap items-end gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          setRange({ from: from ?? undefined, to: to ?? undefined });
        }}
      >
        <DatePicker label="From" value={from} onChange={setFrom} />
        <DatePicker label="Through" value={to} onChange={setTo} />
        <Button type="submit" variant="outline">
          <CalendarSearchIcon aria-hidden />
          Apply dates
        </Button>
      </form>
      {summary.isPending ? (
        <CardSkeleton />
      ) : summary.isError ? (
        <ErrorState error={summary.error} onRetry={() => void summary.refetch()} />
      ) : (
        <Summary data={summary.data} />
      )}
    </Page>
  );
}
