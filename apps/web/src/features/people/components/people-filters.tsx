"use client";

import { Combobox } from "@/components/shared/combobox";
import type { TableState } from "@/components/shared/data-table/use-table-state";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { AccountKind } from "@/lib/api/generated/model";
import {
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import { accountKindLabels } from "../labels";

const anyKind = "any";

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
      <div className="w-full sm:w-56">
        <Combobox
          placeholder="Any company"
          searchPlaceholder="Search companies"
          options={(companies.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
          loading={companies.isPending}
          value={filterValue(table, "companyId")}
          onChange={(value) => table.setFilter("companyId", value)}
        />
      </div>
      <div className="w-full sm:w-56">
        <Combobox
          placeholder="Any department"
          searchPlaceholder="Search departments"
          options={(departments.data ?? []).map((d) => ({ value: d.id, label: d.name }))}
          loading={departments.isPending}
          value={filterValue(table, "departmentId")}
          onChange={(value) => table.setFilter("departmentId", value)}
        />
      </div>
    </>
  );
}

/** The account kind filter of the people list (PPL-61). */
export function AccountKindFilter({ table }: { table: TableState }) {
  return (
    <Select
      value={filterValue(table, "accountKind") ?? anyKind}
      onValueChange={(value) => table.setFilter("accountKind", value === anyKind ? null : value)}
    >
      <SelectTrigger aria-label="Account kind" className="w-auto">
        <SelectValue />
      </SelectTrigger>
      <SelectContent>
        <SelectItem value={anyKind}>Any account kind</SelectItem>
        {Object.values(AccountKind).map((kind) => (
          <SelectItem key={kind} value={kind}>
            {accountKindLabels[kind]}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
