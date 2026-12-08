"use client";

import { useId, useState } from "react";
import { SelectFilter } from "@/components/shared/data-table/select-filter";
import type { TableState } from "@/components/shared/data-table/use-table-state";
import { type PersonOption, PersonPicker } from "@/components/shared/person-picker";
import {
  useListAssetCategoryOptions,
  useListAssetTypeOptions,
} from "@/lib/api/generated/assets/assets";
import { useListEmployees } from "@/lib/api/generated/people/people";
import { assetConditionOptions, assetStatusOptions } from "../labels";

export function filterText(table: TableState, name: string): string {
  const value = table.filters[name];
  return typeof value === "string" ? value : "";
}

function HolderFilter({ table }: { table: TableState }) {
  const labelId = useId();
  const [search, setSearch] = useState("");
  const [selected, setSelected] = useState<PersonOption | null>(null);
  const employees = useListEmployees({ q: search, pageSize: 15 });
  const options: PersonOption[] = (employees.data?.items ?? []).map((person) => ({
    id: person.id,
    displayName: person.name,
    secondary: person.employeeNumber,
    pictureUrl: person.pictureUrl,
  }));
  const currentId = filterText(table, "holderId");
  return (
    <div className="grid gap-2 text-sm">
      <span id={labelId} className="font-medium">
        Holder
      </span>
      <PersonPicker
        aria-labelledby={labelId}
        placeholder="Anyone"
        value={
          selected?.id === currentId
            ? selected
            : (options.find((person) => person.id === currentId) ?? null)
        }
        people={options}
        loading={employees.isPending}
        onSearch={setSearch}
        onChange={(person) => {
          setSelected(person);
          table.setFilter("holderId", person?.id ?? null);
        }}
      />
    </div>
  );
}

export function AssetsFilters({ table }: { table: TableState }) {
  const categoryId = filterText(table, "assetCategoryId");
  const categories = useListAssetCategoryOptions();
  const types = useListAssetTypeOptions(categoryId ? { assetCategoryId: categoryId } : undefined);

  return (
    <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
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
      <HolderFilter table={table} />
    </div>
  );
}
