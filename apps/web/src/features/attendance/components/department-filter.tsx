"use client";

import { Combobox } from "@/components/shared/combobox";
import type { TableState } from "@/components/shared/data-table/use-table-state";
import { Label } from "@/components/ui/label";
import { useListDepartmentOptions } from "@/lib/api/generated/organization/organization";

/** The department filter of the organization attendance list (ATT-63). */
export function DepartmentFilter({ table }: { table: TableState }) {
  const departments = useListDepartmentOptions();
  const value = table.filters["departmentId"];
  return (
    <div className="flex flex-col gap-1">
      <Label htmlFor="attendance-department" className="sr-only">
        Department
      </Label>
      <Combobox
        id="attendance-department"
        placeholder="All departments"
        searchPlaceholder="Search departments"
        emptyText="No department found."
        loading={departments.isPending}
        options={(departments.data ?? []).map((d) => ({ value: d.id, label: d.name }))}
        value={typeof value === "string" ? value : null}
        onChange={(id) => table.setFilter("departmentId", id)}
      />
    </div>
  );
}
