"use client";
import { useId, useState } from "react";
import { type PersonOption, PersonPicker } from "@/components/shared/person-picker";
import { useEmployeeSearch } from "@/lib/api/use-employee-search";
import type { TableState } from "./use-table-state";
export function EmployeeFilter({
  table,
  label,
  name,
}: {
  table: TableState;
  label: string;
  name: string;
}) {
  const labelId = useId();
  const [selected, setSelected] = useState<PersonOption | null>(null);
  const { people: options, onSearch, loading } = useEmployeeSearch();
  const currentId = table.filters[name];
  return (
    <div className="grid gap-2 text-sm">
      <span id={labelId} className="font-medium">
        {label}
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
        loading={loading}
        onSearch={onSearch}
        onChange={(person) => {
          setSelected(person);
          table.setFilter(name, person?.id ?? null);
        }}
      />
    </div>
  );
}
