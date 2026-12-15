"use client";

import { HandMoneyIcon } from "@solar-icons/react/linear/hand-money";
import { AddIcon } from "@solar-icons/react/linear/add";
import { useState } from "react";
import { Combobox } from "@/components/shared/combobox";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText, Money } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { StatusBadge } from "@/components/shared/status-badge";
import { Tabs } from "@/components/shared/url-tabs";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import {
  useListLoanTypeOptions,
  useListMyLoans,
} from "@/lib/api/generated/compensation/compensation";
import type { LoanListItem } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { loanStatusTabs, loanStatuses } from "../labels";
import { LoanFormDialog } from "./loan-form-dialog";

const columns: DataTableColumn<LoanListItem>[] = [
  { id: "loanType", header: "Loan type", cell: (l) => l.loanTypeName },
  {
    id: "status",
    header: "Status",
    sortKey: "status",
    card: "badge",
    cell: (l) => <StatusBadge status={loanStatuses[l.status]} />,
  },
  {
    id: "amount",
    header: "Amount",
    sortKey: "amount",
    align: "end",
    card: "line",
    cell: (l) => <Money amount={l.amount} />,
  },
  {
    id: "submittedAt",
    header: "Submitted",
    sortKey: "submittedAt",
    card: "line",
    cell: (l) => <DateText value={l.submittedAt} />,
  },
  {
    id: "paidOutOn",
    header: "Paid out",
    hideable: true,
    card: "hidden",
    cell: (l) => (l.paidOutOn === null ? "—" : <DateText value={l.paidOutOn} />),
  },
  {
    id: "completedOn",
    header: "Completed",
    hideable: true,
    card: "hidden",
    cell: (l) => (l.completedOn === null ? "—" : <DateText value={l.completedOn} />),
  },
];

// The signed-in person's own loan requests (LOAN-10, LOAN-20).
export function MyLoansPage() {
  const table = useTableState({
    defaultSort: "-submittedAt",
    filters: { status: {}, loanTypeId: {} },
  });
  const list = useListMyLoans(table.params);
  const typesQuery = useListLoanTypeOptions();
  const [requesting, setRequesting] = useState(false);

  const status = table.filters["status"];
  const loanTypeId =
    typeof table.filters["loanTypeId"] === "string" ? table.filters["loanTypeId"] : null;

  const requestButton = (
    <Button onClick={() => setRequesting(true)}>
      <AddIcon aria-hidden />
      Request loan
    </Button>
  );

  return (
    <Page>
      <PageHeader
        title="My loans"
        description="Your loan requests and their current status."
        actions={requestButton}
      />
      <div className="flex flex-col gap-4">
        <Tabs
          label="Status"
          tabs={loanStatusTabs}
          value={typeof status === "string" ? status : "all"}
          onValueChange={(value) => table.setFilter("status", value === "all" ? null : value)}
        />
        <DataTable
          columns={columns}
          query={list}
          table={table}
          filters={
            <div className="flex flex-col gap-1">
              <Label htmlFor="my-loans-type" className="sr-only">
                Loan type
              </Label>
              <Combobox
                id="my-loans-type"
                placeholder="All loan types"
                searchPlaceholder="Search loan types"
                emptyText="No loan type found."
                loading={typesQuery.isPending}
                options={(typesQuery.data ?? []).map((t) => ({ value: t.id, label: t.name }))}
                value={loanTypeId}
                onChange={(value) => table.setFilter("loanTypeId", value)}
              />
            </div>
          }
          emptyState={{
            icon: HandMoneyIcon,
            title: "You have no loan requests yet.",
            action: requestButton,
          }}
          rowName={(l) => `${l.loanTypeName}, ${l.submittedAt}`}
          rowHref={(l) => routes.loan(l.id)}
        />
      </div>
      {requesting && <LoanFormDialog onClose={() => setRequesting(false)} />}
    </Page>
  );
}
