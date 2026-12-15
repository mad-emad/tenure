"use client";

import { HandMoneyIcon } from "@solar-icons/react/linear/hand-money";
import { AddIcon } from "@solar-icons/react/linear/add";
import { useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { Button } from "@/components/ui/button";
import { useListLoanTypes } from "@/lib/api/generated/compensation/compensation";
import type { LoanTypeResponse } from "@/lib/api/generated/model";
import { DeleteLoanTypeDialog } from "./delete-loan-type-dialog";
import { LoanTypeFormDialog } from "./loan-type-form-dialog";

const columns: DataTableColumn<LoanTypeResponse>[] = [
  { id: "name", header: "Name", sortKey: "name", cell: (t) => t.name },
  {
    id: "isActive",
    header: "Availability",
    sortKey: "isActive",
    card: "line",
    cell: (t) => (
      <span className={t.isActive ? "" : "text-muted-foreground"}>
        {t.isActive ? "Active" : "Switched off"}
      </span>
    ),
  },
  {
    id: "loanCount",
    header: "Loans",
    align: "end",
    card: "line",
    cell: (t) => <span className="tabular-nums">{t.loanCount}</span>,
  },
  {
    id: "description",
    header: "Description",
    hideable: true,
    card: "hidden",
    cell: (t) => (t.description === "" ? "—" : t.description),
  },
];

/** The Loan types management tab on `/admin/loans` (LOAN-01 to LOAN-03). */
export function LoanTypesPanel({
  creating,
  onStartCreate,
  onCloseCreate,
}: {
  creating: boolean;
  onStartCreate: () => void;
  onCloseCreate: () => void;
}) {
  const table = useTableState({ defaultSort: "name" });
  const list = useListLoanTypes(table.params);
  const [editing, setEditing] = useState<LoanTypeResponse | null>(null);
  const [deleting, setDeleting] = useState<LoanTypeResponse | null>(null);

  return (
    <>
      <DataTable
        columns={columns}
        query={list}
        table={table}
        searchLabel="Search loan types"
        emptyState={{
          icon: HandMoneyIcon,
          title: "No loan types yet.",
          action: (
            <Button onClick={onStartCreate}>
              <AddIcon aria-hidden />
              Add loan type
            </Button>
          ),
        }}
        rowActions={(t) => [
          { label: "Edit", onSelect: () => setEditing(t) },
          { label: "Delete", onSelect: () => setDeleting(t), destructive: true },
        ]}
      />
      {creating && <LoanTypeFormDialog onClose={onCloseCreate} />}
      {editing !== null && (
        <LoanTypeFormDialog loanType={editing} onClose={() => setEditing(null)} />
      )}
      {deleting !== null && (
        <DeleteLoanTypeDialog loanType={deleting} onClose={() => setDeleting(null)} />
      )}
    </>
  );
}
