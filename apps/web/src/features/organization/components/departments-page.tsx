"use client";

import { AddIcon } from "@solar-icons/react/linear/add";
import { Buildings2Icon } from "@solar-icons/react/linear/buildings-2";
import { useMemo, useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { TagDot, tagColorsFor } from "@/components/shared/tag-dot";
import { Button } from "@/components/ui/button";
import type { ListDepartmentsItem } from "@/lib/api/generated/model";
import {
  useListDepartmentOptions,
  useListDepartments,
} from "@/lib/api/generated/organization/organization";
import { AssignPeopleDialog } from "./assign-people-dialog";
import { DeleteDepartmentDialog } from "./delete-department-dialog";
import { DepartmentFormDialog } from "./department-form-dialog";
import { PeopleCount } from "./people-count";

// A department's colour is the one the Directory gives it: its place among all the names.
function columnsFor(names: readonly string[]): DataTableColumn<ListDepartmentsItem>[] {
  const colors = tagColorsFor(names);
  return [
    {
      id: "name",
      header: "Name",
      sortKey: "name",
      cell: (d) => (
        <span className="inline-flex items-center gap-2">
          <TagDot color={colors.get(d.name.trim()) ?? "blue"} />
          {d.name}
        </span>
      ),
      note: (d) => (d.description === "" ? null : d.description),
    },
    {
      id: "people",
      header: "People",
      card: "badge",
      align: "end",
      cell: (d) => <PeopleCount count={d.peopleCount} />,
    },
  ];
}

// The departments of the organization (02-rules/organization.md ORG-20 to ORG-25). The page is
// in the Organization area, so every person who can open it is an Admin and the actions need no
// `can` flags (API-25).
export function DepartmentsPage() {
  const table = useTableState({ defaultSort: "name" });
  const departments = useListDepartments(table.params);
  const [editing, setEditing] = useState<ListDepartmentsItem | "new" | null>(null);
  const [deleting, setDeleting] = useState<ListDepartmentsItem | null>(null);
  const [assigning, setAssigning] = useState<ListDepartmentsItem | null>(null);
  // Every department has a colour of its own, the same as in the Directory.
  const options = useListDepartmentOptions();
  const columns = useMemo(
    () => columnsFor((options.data ?? []).map((d) => d.name)),
    [options.data],
  );

  const addButton = (
    <Button onClick={() => setEditing("new")}>
      <AddIcon aria-hidden />
      Add department
    </Button>
  );

  return (
    <Page>
      <PageHeader title="Departments" actions={addButton} />
      <DataTable
        columns={columns}
        query={departments}
        table={table}
        searchLabel="Search departments"
        emptyState={{ icon: Buildings2Icon, title: "No departments yet", action: addButton }}
        rowActions={(d) => [
          { label: "Edit", onSelect: () => setEditing(d) },
          { label: "Assign people", onSelect: () => setAssigning(d) },
          { label: "Delete", onSelect: () => setDeleting(d), destructive: true },
        ]}
      />
      {editing !== null && (
        <DepartmentFormDialog
          department={editing === "new" ? null : editing}
          onClose={() => setEditing(null)}
        />
      )}
      {assigning !== null && (
        <AssignPeopleDialog department={assigning} onClose={() => setAssigning(null)} />
      )}
      {deleting !== null && (
        <DeleteDepartmentDialog department={deleting} onClose={() => setDeleting(null)} />
      )}
    </Page>
  );
}
