"use client";

import type { ReactNode } from "react";
import { Combobox, type ComboboxOption } from "@/components/shared/combobox";
import { type FieldControlProps, FieldFrame } from "@/components/shared/field-frame";
import { OptionSelect } from "@/components/ui/select";

// Every filter of a list (10-interface.md UI-39, A11Y-07): a visible label over its control, the
// same 224 px from `sm` (full width in the phone's filter sheet), so a toolbar of filters reads as
// one row. Its "all" choice is the empty value.
export function FilterFrame({
  label,
  children,
}: {
  label: string;
  children: (control: FieldControlProps) => ReactNode;
}) {
  return (
    <FieldFrame label={label} className="w-full sm:w-56">
      {children}
    </FieldFrame>
  );
}

/** A row of filters above a list that is not a `DataTable`, lined up as the table toolbar's. */
export function FilterBar({ children }: { children: ReactNode }) {
  return (
    <div data-print="hide" className="flex flex-col gap-2 sm:flex-row sm:flex-wrap sm:items-end">
      {children}
    </div>
  );
}

const all = "all";

/** A filter on one value from a short list. */
export function SelectFilter({
  label,
  value,
  onChange,
  options,
  allLabel = "All",
}: {
  label: string;
  value: string | null;
  onChange: (value: string | null) => void;
  options: readonly { value: string; label: string }[];
  allLabel?: string;
}) {
  return (
    <FilterFrame label={label}>
      {(control) => (
        <OptionSelect
          {...control}
          options={[{ value: all, label: allLabel }, ...options]}
          value={value || all}
          onValueChange={(next) => onChange(next === all ? null : next)}
        />
      )}
    </FilterFrame>
  );
}

/** A filter on one value from a long, searchable list (companies, departments, types). */
export function ComboboxFilter({
  label,
  allLabel,
  searchPlaceholder,
  ...combobox
}: {
  label: string;
  /** The empty choice, shown in the field: "Any company". */
  allLabel: string;
  searchPlaceholder?: string;
  value: string | null;
  onChange: (value: string | null) => void;
  options: ComboboxOption[];
  loading?: boolean;
}) {
  return (
    <FilterFrame label={label}>
      {(control) => (
        <Combobox
          {...control}
          {...combobox}
          placeholder={allLabel}
          searchPlaceholder={searchPlaceholder}
        />
      )}
    </FilterFrame>
  );
}
