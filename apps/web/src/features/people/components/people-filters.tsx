"use client";

import { ComboboxFilter, SelectFilter } from "@/components/shared/data-table/select-filter";
import type { TableState } from "@/components/shared/data-table/use-table-state";
import { AccountKind } from "@/lib/api/generated/model";
import {
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import { accountKindLabels } from "../labels";

/** The one value of a single-choice filter, or null when it is not set. */
export function filterValue(table: Pick<TableState, "filters">, name: string): string | null {
  const value = table.filters[name];
  return typeof value === "string" && value !== "" ? value : null;
}

/** The company and department filters of the people list and the directory (PPL-60, PPL-61). */
export function CompanyDepartmentFilters({ table }: { table: TableState }) {
  const companies = useListCompanyOptions();
  const departments = useListDepartmentOptions();
  return (
    <>
      <ComboboxFilter
        label="Company"
        allLabel="Any company"
        searchPlaceholder="Search companies"
        options={(companies.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
        loading={companies.isPending}
        value={filterValue(table, "companyId")}
        onChange={(value) => table.setFilter("companyId", value)}
      />
      <ComboboxFilter
        label="Department"
        allLabel="Any department"
        searchPlaceholder="Search departments"
        options={(departments.data ?? []).map((d) => ({ value: d.id, label: d.name }))}
        loading={departments.isPending}
        value={filterValue(table, "departmentId")}
        onChange={(value) => table.setFilter("departmentId", value)}
      />
    </>
  );
}

const accountKinds = Object.values(AccountKind).map((kind) => ({
  value: kind,
  label: accountKindLabels[kind],
}));

/** The account kind filter of the people list (PPL-61). */
export function AccountKindFilter({ table }: { table: TableState }) {
  return (
    <SelectFilter
      label="Account kind"
      allLabel="Any account kind"
      options={accountKinds}
      value={filterValue(table, "accountKind")}
      onChange={(value) => table.setFilter("accountKind", value)}
    />
  );
}
