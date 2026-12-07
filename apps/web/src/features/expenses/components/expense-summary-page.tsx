"use client";

import { useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { DateText, Money } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { CardSkeleton } from "@/components/shared/skeletons";
import { StatusBadge } from "@/components/shared/status-badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { useGetExpenseSummary } from "@/lib/api/generated/expenses/expenses";
import type { GetExpenseSummaryParams, GetExpenseSummaryResponse } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";

function Summary({ data }: { data: GetExpenseSummaryResponse }) {
  const months = new Intl.DateTimeFormat("en-US", {
    month: "short",
    year: "numeric",
    timeZone: "UTC",
  });
  return (
    <div className="grid gap-4">
      <p className="text-sm text-muted-foreground">
        <DateText value={data.from} show="range" end={data.to} />
      </p>
      <dl className="grid gap-3 sm:grid-cols-3">
        <Card className="p-4">
          <dt>Paid requests</dt>
          <dd className="text-xl font-semibold">{data.paidRequests}</dd>
        </Card>
        <Card className="p-4">
          <dt>Paid amount</dt>
          <dd className="text-xl font-semibold">
            <Money amount={data.paidAmount} />
          </dd>
        </Card>
        <Card className="p-4">
          <dt>Waiting now</dt>
          <dd className="text-xl font-semibold">{data.waitingRequests}</dd>
        </Card>
      </dl>
      <div className="grid gap-4 lg:grid-cols-2">
        <Card className="grid content-start gap-3 p-4">
          <h2 className="font-semibold">Paid amount by category</h2>
          {data.paidByCategory.length === 0 ? (
            <EmptyState title="No payments in this range." />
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
        <Card className="grid content-start gap-3 p-4">
          <h2 className="font-semibold">Requests by status</h2>
          <dl className="grid gap-2">
            {data.requestsByStatus.map((row) => (
              <div className="flex justify-between gap-4" key={row.status}>
                <dt>
                  <StatusBadge status={row.status} />
                </dt>
                <dd>{row.count}</dd>
              </div>
            ))}
          </dl>
        </Card>
      </div>
      <Card className="grid gap-3 p-4">
        <h2 className="font-semibold">Paid per month</h2>
        <dl className="grid gap-x-6 gap-y-2 sm:grid-cols-2">
          {data.paidPerMonth.map((row) => (
            <div className="flex justify-between gap-4" key={`${row.year}-${row.month}`}>
              <dt>{months.format(new Date(Date.UTC(row.year, row.month - 1, 1)))}</dt>
              <dd>
                <Money amount={row.amount} />
              </dd>
            </div>
          ))}
        </dl>
      </Card>
    </div>
  );
}

export function ExpenseSummaryPage() {
  const { organization } = useSession();
  const [range, setRange] = useState<GetExpenseSummaryParams>({});
  const summary = useGetExpenseSummary(range);
  return (
    <Page variant="wide">
      <PageHeader
        title="Expense summary"
        description={`All amounts in ${organization.currency}.`}
        tabs={<RouteTabs of={routes.admin.expenses} />}
      />
      <form
        className="flex flex-wrap items-end gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          const fields = new FormData(event.currentTarget);
          const from = fields.get("from");
          const to = fields.get("to");
          setRange({
            from: typeof from === "string" && from ? from : undefined,
            to: typeof to === "string" && to ? to : undefined,
          });
        }}
      >
        <label className="grid gap-1 text-sm" htmlFor="expense-summary-from">
          From <Input id="expense-summary-from" type="date" name="from" />
        </label>
        <label className="grid gap-1 text-sm" htmlFor="expense-summary-to">
          Through <Input id="expense-summary-to" type="date" name="to" />
        </label>
        <Button type="submit" variant="outline">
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
