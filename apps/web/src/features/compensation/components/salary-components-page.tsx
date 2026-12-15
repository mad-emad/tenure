"use client";

import { WalletMoneyIcon } from "@solar-icons/react/linear/wallet-money";
import { AddIcon } from "@solar-icons/react/linear/add";
import { useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { Tabs } from "@/components/shared/url-tabs";
import { Button } from "@/components/ui/button";
import { useListSalaryComponents } from "@/lib/api/generated/compensation/compensation";
import type { SalaryComponentResponse } from "@/lib/api/generated/model";
import { componentKindLabels, componentKindTabs } from "../labels";
import { DeleteSalaryComponentDialog } from "./delete-salary-component-dialog";
import { SalaryComponentFormDialog } from "./salary-component-form-dialog";

const columns: DataTableColumn<SalaryComponentResponse>[] = [
  { id: "name", header: "Name", sortKey: "name", cell: (c) => c.name },
  {
    id: "kind",
    header: "Kind",
    sortKey: "kind",
    card: "line",
    cell: (c) => componentKindLabels[c.kind],
  },
  {
    id: "status",
    header: "Availability",
    sortKey: "isActive",
    card: "line",
    cell: (c) => (
      <span className={c.isActive ? "" : "text-muted-foreground"}>
        {c.isActive ? "Active" : "Switched off"}
      </span>
    ),
  },
  {
    id: "peopleCount",
    header: "People",
    align: "end",
    hideable: true,
    cell: (c) => <span className="tabular-nums">{c.peopleCount}</span>,
  },
  {
    id: "description",
    header: "Description",
    hideable: true,
    card: "hidden",
    cell: (c) => (c.description === "" ? "—" : c.description),
  },
];

// Organization catalogue of salary components (COMP-01 to COMP-05).
export function SalaryComponentsPage() {
  const table = useTableState({ defaultSort: "name", filters: { kind: {} } });
  const list = useListSalaryComponents(table.params);
  const [creating, setCreating] = useState(false);
  const [editing, setEditing] = useState<SalaryComponentResponse | null>(null);
  const [deleting, setDeleting] = useState<SalaryComponentResponse | null>(null);
  const kind = table.filters["kind"];

  const addButton = (
    <Button onClick={() => setCreating(true)}>
      <AddIcon aria-hidden />
      Add component
    </Button>
  );

  return (
    <Page>
      <PageHeader title="Compensation" tabs={<RouteTabs />} actions={addButton} />
      <div className="flex flex-col gap-4">
        <Tabs
          label="Component kind"
          tabs={componentKindTabs}
          value={typeof kind === "string" ? kind : "all"}
          onValueChange={(value) => table.setFilter("kind", value === "all" ? null : value)}
        />
        <DataTable
          columns={columns}
          query={list}
          table={table}
          searchLabel="Search salary components"
          emptyState={{
            icon: WalletMoneyIcon,
            title: "No salary components yet.",
            action: addButton,
          }}
          rowActions={(c) => [
            { label: "Edit", onSelect: () => setEditing(c) },
            { label: "Delete", onSelect: () => setDeleting(c), destructive: true },
          ]}
        />
      </div>
      {creating && <SalaryComponentFormDialog onClose={() => setCreating(false)} />}
      {editing !== null && (
        <SalaryComponentFormDialog component={editing} onClose={() => setEditing(null)} />
      )}
      {deleting !== null && (
        <DeleteSalaryComponentDialog component={deleting} onClose={() => setDeleting(null)} />
      )}
    </Page>
  );
}
