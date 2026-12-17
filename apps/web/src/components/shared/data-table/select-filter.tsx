"use client";

import { EraserIcon } from "@solar-icons/react/linear/eraser";
import type { ComponentProps, ReactNode } from "react";
import { Combobox, type ComboboxOption } from "@/components/shared/combobox";
import { DateRangeControl } from "@/components/shared/date-picker-shell";
import { type FieldControlProps, FieldFrame } from "@/components/shared/field-frame";
import { Button } from "@/components/ui/button";
import { SearchInput } from "@/components/ui/input";
import { OptionSelect } from "@/components/ui/select";
import { cn } from "@/lib/utils";

// The one source of every list's search and filters (10-interface.md UI-39, A11Y-07). In a row,
// from `sm`, a filter is 192 px and names itself in its empty choice ("All statuses"), so its
// label is kept for screen readers only and the row is one line of fields; the search is the wide
// one, 288 px. On a phone a `FilterBar` keeps the same line in the same proportion (three parts
// search, two parts filter), and a filter in the table toolbar's sheet is full width with its
// label above. Its "all" choice is the empty value.
const filterWidth = "w-full sm:w-48";
const searchWidth = "w-full sm:w-72";

export function FilterFrame({
  label,
  children,
}: {
  label: string;
  children: (control: FieldControlProps) => ReactNode;
}) {
  return (
    <FieldFrame label={label} className={cn(filterWidth, "sm:[&>label]:sr-only")}>
      {children}
    </FieldFrame>
  );
}

/** A row of search and filters above a list that is not a `DataTable`, as the table toolbar's. */
export function FilterBar({ children }: { children: ReactNode }) {
  return (
    <div
      data-print="hide"
      className={cn(
        "grid grid-cols-[minmax(0,3fr)_minmax(0,2fr)] items-center gap-2 sm:flex sm:flex-wrap",
        // A field alone on its line takes the whole line, and no label stands above a field here.
        "[&_label]:sr-only max-sm:[&>:last-child:nth-child(odd)]:col-span-2",
      )}
    >
      {children}
    </div>
  );
}

/** The search of a list: no label above it, its words in the field, wider than a filter. */
export function SearchFilter({
  label,
  className,
  ...props
}: { label: string } & Omit<ComponentProps<typeof SearchInput>, "aria-label">) {
  return (
    <SearchInput
      aria-label={label}
      placeholder={label}
      maxLength={100}
      className={cn(searchWidth, className)}
      {...props}
    />
  );
}

/** Empties the search and every filter; shown only while something narrows the list. */
export function ClearFilters({ onClear }: { onClear: () => void }) {
  return (
    <Button variant="ghost" onClick={onClear}>
      <EraserIcon aria-hidden />
      Clear
    </Button>
  );
}

const all = "all";

/** A filter on one value from a short list. */
export function SelectFilter({
  label,
  value,
  onChange,
  options,
  allLabel = `${label}: all`,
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

/**
 * A filter on a span of dates, one field for both ends, so the first day can never come after the
 * last (the lists refuse such a span). One day alone is a span of that day.
 */
export function DateRangeFilter({
  label,
  from,
  to,
  onChange,
}: {
  label: string;
  from: string | null | undefined;
  to: string | null | undefined;
  onChange: (from: string | null, to: string | null) => void;
}) {
  // A list hands an unset end over as null or as an empty string; both mean "not set".
  const first = from || null;
  const last = to || null;
  const start = first ?? last;
  const end = last ?? first;
  return (
    <FilterFrame label={label}>
      {(control) => (
        <DateRangeControl
          label={label}
          control={control}
          placeholder={label}
          value={start === null || end === null ? null : { start, end }}
          onChange={(range) => onChange(range?.start ?? null, range?.end ?? null)}
        />
      )}
    </FilterFrame>
  );
}
