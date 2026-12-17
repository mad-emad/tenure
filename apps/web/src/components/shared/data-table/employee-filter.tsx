"use client";
import { useState } from "react";
import { type PersonOption, PersonPicker } from "@/components/shared/person-picker";
import { FilterFrame } from "./select-filter";
import type { TableState } from "./use-table-state";

/**
 * A table filter on one person. It fetches nothing (WEB-31): the feature passes the search, for
 * Admin filters `useEmployeeSearch(currentId)` from `lib/api`, which also resolves the person
 * the URL already holds.
 */
export function EmployeeFilter({
  table,
  label,
  name,
  search,
}: {
  table: TableState;
  label: string;
  name: string;
  search: {
    people: PersonOption[];
    onSearch: (query: string) => void;
    loading: boolean;
    selected: PersonOption | null;
  };
}) {
  const [picked, setPicked] = useState<PersonOption | null>(null);
  const currentId = table.filters[name];
  const value =
    picked !== null && picked.id === currentId
      ? picked
      : search.selected?.id === currentId
        ? search.selected
        : null;
  return (
    <FilterFrame label={label}>
      {(control) => (
        <PersonPicker
          {...control}
          placeholder={`Any ${label.toLowerCase()}`}
          value={value}
          people={search.people}
          loading={search.loading}
          onSearch={search.onSearch}
          onChange={(person) => {
            setPicked(person);
            table.setFilter(name, person?.id ?? null);
          }}
        />
      )}
    </FilterFrame>
  );
}
