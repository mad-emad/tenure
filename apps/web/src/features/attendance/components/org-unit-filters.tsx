"use client";

import { Combobox, type ComboboxOption } from "@/components/shared/combobox";
import type { TableState } from "@/components/shared/data-table/use-table-state";
import { Label } from "@/components/ui/label";
import {
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";

type OptionFilterProps = {
  table: TableState;
  filter: "companyId" | "departmentId";
  label: string;
  noun: string;
  options: ComboboxOption[];
  loading: boolean;
};

function OptionFilter({ table, filter, label, noun, options, loading }: OptionFilterProps) {
  const value = table.filters[filter];
  const id = `attendance-${filter}`;
  return (
    <div className="flex flex-col gap-1">
      <Label htmlFor={id} className="sr-only">
        {label}
      </Label>
      <Combobox
        id={id}
        placeholder={`All ${noun}`}
        searchPlaceholder={`Search ${noun}`}
        emptyText={`No ${label.toLowerCase()} found.`}
        loading={loading}
        options={options}
        value={typeof value === "string" ? value : null}
        onChange={(chosen) => table.setFilter(filter, chosen)}
      />
    </div>
  );
}

/** The company filter of the organization attendance list (ATT-63). */
export function CompanyFilter({ table }: { table: TableState }) {
  const companies = useListCompanyOptions();
  return (
    <OptionFilter
      table={table}
      filter="companyId"
      label="Company"
      noun="companies"
      loading={companies.isPending}
      options={(companies.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
    />
  );
}

/** The department filter of the organization attendance list (ATT-63). */
export function DepartmentFilter({ table }: { table: TableState }) {
  const departments = useListDepartmentOptions();
  return (
    <OptionFilter
      table={table}
      filter="departmentId"
      label="Department"
      noun="departments"
      loading={departments.isPending}
      options={(departments.data ?? []).map((d) => ({ value: d.id, label: d.name }))}
    />
  );
}
