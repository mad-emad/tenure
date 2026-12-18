"use client";
import { EmployeeFilter } from "@/components/shared/data-table/employee-filter";

import { SelectFilter } from "@/components/shared/data-table/select-filter";
import type { TableState } from "@/components/shared/data-table/use-table-state";
import { useEmployeeSearch } from "@/lib/api/use-employee-search";
import {
  useListAssetCategoryOptions,
  useListAssetTypeOptions,
} from "@/lib/api/generated/assets/assets";
import { assetConditionOptions, assetStatusOptions } from "../labels";

export function filterText(table: TableState, name: string): string {
  const value = table.filters[name];
  return typeof value === "string" ? value : "";
}

export function AssetsFilters({ table }: { table: TableState }) {
  const categoryId = filterText(table, "assetCategoryId");
  const holders = useEmployeeSearch(filterText(table, "holderId") || null);
  const categories = useListAssetCategoryOptions();
  const types = useListAssetTypeOptions(categoryId ? { assetCategoryId: categoryId } : undefined);

  return (
    // A fragment, so each filter sits in the toolbar's own line and wraps from its start edge.
    <>
      <SelectFilter
        label="Status"
        value={filterText(table, "status")}
        onChange={(next) => table.setFilter("status", next)}
        allLabel="All statuses"
        options={assetStatusOptions}
      />
      <SelectFilter
        label="Category"
        value={categoryId}
        onChange={(next) => {
          table.setFilter("assetCategoryId", next);
          table.setFilter("assetTypeId", null);
        }}
        allLabel="All categories"
        options={(categories.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
      />
      <SelectFilter
        label="Type"
        value={filterText(table, "assetTypeId")}
        onChange={(next) => table.setFilter("assetTypeId", next)}
        allLabel="All types"
        options={(types.data ?? []).map((t) => ({ value: t.id, label: t.name }))}
      />
      <SelectFilter
        label="Condition"
        value={filterText(table, "condition")}
        onChange={(next) => table.setFilter("condition", next)}
        allLabel="All conditions"
        options={assetConditionOptions}
      />
      <SelectFilter
        label="Recovery"
        value={filterText(table, "holderEnded")}
        onChange={(next) => table.setFilter("holderEnded", next)}
        allLabel="All assets"
        options={[{ value: "true", label: "To recover (employment ended)" }]}
      />
      <EmployeeFilter label="Holder" name="holderId" table={table} search={holders} />
    </>
  );
}
