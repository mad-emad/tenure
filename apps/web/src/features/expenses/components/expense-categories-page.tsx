"use client";

import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { TagIcon } from "@solar-icons/react/linear/tag";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { TagDot } from "@/components/shared/tag-dot";
import { Button } from "@/components/ui/button";
import {
  useDeleteExpenseCategory,
  useListExpenseCategories,
} from "@/lib/api/generated/expenses/expenses";
import type { ListExpenseCategoriesItem } from "@/lib/api/generated/model";
import { problemMessage } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useInvalidateExpenseCategories } from "../hooks/use-invalidate-expenses";
import { ExpenseCategoryForm } from "./expense-category-form";

const columns: DataTableColumn<ListExpenseCategoriesItem>[] = [
  {
    id: "name",
    header: "Category",
    sortKey: "name",
    cell: (row) => (
      <span className="flex items-center gap-2">
        <TagDot color={row.color} />
        <span className="min-w-0 break-words">{row.name}</span>
      </span>
    ),
  },
  {
    id: "description",
    header: "Description",
    hideable: true,
    cell: (row) => row.description || "—",
  },
  {
    id: "fieldCount",
    header: "Custom fields",
    align: "end",
    cell: (row) => <span className="tabular-nums">{row.fieldCount}</span>,
  },
  {
    id: "itemCount",
    header: "Expense items",
    align: "end",
    cell: (row) => <span className="tabular-nums">{row.itemCount}</span>,
  },
];

export function ExpenseCategoriesPage() {
  const table = useTableState({ defaultSort: "name" });
  const categories = useListExpenseCategories(table.params);
  const [editing, setEditing] = useState<string | null>(null);
  const [deleting, setDeleting] = useState<ListExpenseCategoriesItem | null>(null);
  const remove = useDeleteExpenseCategory();
  const invalidate = useInvalidateExpenseCategories();
  return (
    <Page>
      <PageHeader
        title="Expense categories"
        tabs={<RouteTabs of={routes.admin.expenses} />}
        actions={
          <Button onClick={() => setEditing("new")}>
            <AddCircleIcon aria-hidden />
            Add category
          </Button>
        }
      />
      <DataTable
        columns={columns}
        query={categories}
        table={table}
        searchLabel="Search categories"
        emptyState={{ icon: TagIcon, title: "No expense categories yet." }}
        rowName={(row) => row.name}
        rowActions={(row) => [
          { label: "Edit category", onSelect: () => setEditing(row.id) },
          { label: "Delete category", destructive: true, onSelect: () => setDeleting(row) },
        ]}
      />
      {editing !== null && (
        <ExpenseCategoryForm
          id={editing === "new" ? undefined : editing}
          onClose={() => setEditing(null)}
        />
      )}
      {deleting && (
        <ConfirmDialog
          open
          onOpenChange={(open) => {
            if (!open) {
              remove.reset();
              setDeleting(null);
            }
          }}
          title="Delete expense category?"
          description="Only unused categories can be deleted."
          confirmLabel="Delete category"
          destructive
          variant="typed"
          recordName={deleting.name}
          pending={remove.isPending}
          error={remove.isError ? problemMessage(remove.error, "expense category") : undefined}
          onConfirm={async () => {
            await remove.mutateAsync({ id: deleting.id });
            await invalidate();
            notify.success("Expense category deleted.");
          }}
        />
      )}
    </Page>
  );
}
