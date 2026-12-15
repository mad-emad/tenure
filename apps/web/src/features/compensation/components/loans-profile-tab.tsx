"use client";

import { HandMoneyIcon } from "@solar-icons/react/linear/hand-money";
import { AddIcon } from "@solar-icons/react/linear/add";
import { useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { type ListQuery } from "@/components/shared/data-table/types";
import { type TableState, useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText, Money } from "@/components/shared/format";
import { StatusBadge } from "@/components/shared/status-badge";
import { Button } from "@/components/ui/button";
import { useListLoans, useListMyLoans } from "@/lib/api/generated/compensation/compensation";
import type { LoanListItem } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { loanStatuses } from "../labels";
import { LoanFormDialog } from "./loan-form-dialog";

const columns: DataTableColumn<LoanListItem>[] = [
  { id: "type", header: "Loan type", cell: (loan) => loan.loanTypeName },
  {
    id: "status",
    header: "Status",
    sortKey: "status",
    card: "badge",
    cell: (loan) => <StatusBadge status={loanStatuses[loan.status]} />,
  },
  {
    id: "amount",
    header: "Amount",
    sortKey: "amount",
    align: "end",
    card: "line",
    cell: (loan) => <Money amount={loan.amount} />,
  },
  {
    id: "submitted",
    header: "Submitted",
    sortKey: "submittedAt",
    cell: (loan) => <DateText value={loan.submittedAt} />,
  },
  {
    id: "paidOut",
    header: "Paid out",
    cell: (loan) => (loan.paidOutOn === null ? "—" : <DateText value={loan.paidOutOn} />),
  },
];

function ProfileLoansContent({
  query,
  canRequest,
  table,
}: {
  query: ListQuery<LoanListItem>;
  table: TableState;
  canRequest: boolean;
}) {
  const [requesting, setRequesting] = useState(false);

  const requestButton = canRequest ? (
    <Button onClick={() => setRequesting(true)}>
      <AddIcon aria-hidden />
      Request loan
    </Button>
  ) : undefined;

  return (
    <section aria-labelledby="loans-tab-heading" className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 id="loans-tab-heading" className="text-lg font-semibold">
          Loans
        </h2>
        {requestButton}
      </div>
      <DataTable
        columns={columns}
        query={query}
        table={table}
        emptyState={{ icon: HandMoneyIcon, title: "No loan requests.", action: requestButton }}
        rowName={(loan) => loan.loanTypeName}
        rowHref={(loan) => routes.loan(loan.id)}
      />
      {requesting && <LoanFormDialog onClose={() => setRequesting(false)} />}
    </section>
  );
}

function SelfLoansTab() {
  const table = useTableState({ defaultSort: "-submittedAt" });
  const query = useListMyLoans(table.params);
  return <ProfileLoansContent query={query} table={table} canRequest />;
}

function PersonLoansTab({ employeeId }: { employeeId: string }) {
  const table = useTableState({ defaultSort: "-submittedAt" });
  const query = useListLoans({ ...table.params, employeeId });
  return <ProfileLoansContent query={query} table={table} canRequest={false} />;
}

// The loans tab of a person's private profile (01-product.md M13, D79). Uses the self endpoint on
// one's own profile (LOAN-20) and the Admin list filtered to the person on another profile.
export function LoansProfileTab({ employeeId }: { employeeId: string }) {
  const { user } = useSession();
  return user.employeeId === employeeId ? (
    <SelfLoansTab />
  ) : (
    <PersonLoansTab employeeId={employeeId} />
  );
}
