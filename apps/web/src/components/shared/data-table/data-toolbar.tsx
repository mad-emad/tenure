"use client";

import { CheckIcon } from "@solar-icons/react/linear/check";
import { Columns3Icon } from "@solar-icons/react/linear/columns-3";
import { EraserIcon } from "@solar-icons/react/linear/eraser";
import { Tuning2Icon } from "@solar-icons/react/linear/tuning-2";
import { type ReactNode, useState } from "react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuCheckboxItem,
  DropdownMenuContent,
  DropdownMenuLabel,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { Sheet, SheetBody, SheetContent, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import { ClearFilters, SearchFilter } from "./select-filter";
import type { TableState } from "./use-table-state";

export type ToggleableColumn = {
  id: string;
  header: string;
  visible: boolean;
  toggle: (visible: boolean) => void;
};

// The search box, typed locally and sent to the URL through the table state's debounce.
function SearchBox({ label, table }: { label: string; table: TableState }) {
  const [text, setText] = useState(table.q);
  const [shown, setShown] = useState(table.q);
  // "Clear filters" or Back changes the URL's search; adopt it during render (no effect needed).
  if (shown !== table.q) {
    setShown(table.q);
    setText(table.q);
  }
  return (
    <SearchFilter
      label={label}
      value={text}
      className="min-w-0 flex-1 sm:flex-none"
      onChange={(event) => {
        setText(event.target.value);
        table.setSearch(event.target.value);
      }}
    />
  );
}

// Below `sm` the filters move into a button beside the search, opening a bottom sheet where each
// has its label (UI-39).
function FilterSheet({
  count,
  onClear,
  children,
}: {
  count: number;
  onClear: () => void;
  children: ReactNode;
}) {
  const [open, setOpen] = useState(false);
  return (
    <>
      <Button variant="outline" className="shrink-0 sm:hidden" onClick={() => setOpen(true)}>
        <Tuning2Icon aria-hidden />
        Filters
        {count > 0 ? <Badge variant="secondary">{count}</Badge> : null}
      </Button>
      <Sheet open={open} onOpenChange={setOpen}>
        <SheetContent side="bottom">
          <SheetHeader>
            <SheetTitle>Filters</SheetTitle>
          </SheetHeader>
          <SheetBody className="flex flex-col gap-4">
            {children}
            <div className="grid grid-cols-2 gap-2 pt-2">
              <Button variant="outline" disabled={count === 0} onClick={onClear}>
                <EraserIcon aria-hidden />
                Clear
              </Button>
              <Button onClick={() => setOpen(false)}>
                <CheckIcon aria-hidden />
                Show
              </Button>
            </div>
          </SheetBody>
        </SheetContent>
      </Sheet>
    </>
  );
}

// The search, the filters (a row from `sm`, a sheet on a phone) and "Clear" while something
// narrows the list.
function Narrowing({
  table,
  searchLabel,
  filters,
}: {
  table: TableState;
  searchLabel: string | undefined;
  filters: ReactNode;
}) {
  if (searchLabel === undefined && filters === undefined) {
    return null;
  }
  return (
    <div className="flex items-center gap-2 sm:contents">
      {searchLabel === undefined ? null : <SearchBox label={searchLabel} table={table} />}
      {filters === undefined ? null : (
        <>
          <div className="hidden flex-wrap items-center gap-2 sm:flex">{filters}</div>
          <FilterSheet count={table.activeFilterCount} onClear={table.clearFilters}>
            {filters}
          </FilterSheet>
        </>
      )}
      {table.narrowed ? (
        <div className="hidden sm:block">
          <ClearFilters onClear={table.clearFilters} />
        </div>
      ) : null}
    </div>
  );
}

function ColumnMenu({ columns }: { columns: ToggleableColumn[] }) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="outline" className="ms-auto max-md:hidden">
          <Columns3Icon aria-hidden />
          Columns
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuLabel>Show columns</DropdownMenuLabel>
        {columns.map((column) => (
          <DropdownMenuCheckboxItem
            key={column.id}
            checked={column.visible}
            onCheckedChange={(checked) => column.toggle(checked)}
            onSelect={(event) => event.preventDefault()}
          >
            {column.header}
          </DropdownMenuCheckboxItem>
        ))}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

// Above a DataTable, in this order: search, filters, the column menu, and the bulk actions with
// the number selected (10-interface.md UI-39).
export function DataToolbar({
  table,
  searchLabel,
  filters,
  columns,
  selectedCount = 0,
  bulkActions,
}: {
  table: TableState;
  searchLabel?: string;
  filters?: ReactNode;
  columns: ToggleableColumn[];
  selectedCount?: number;
  bulkActions?: ReactNode;
}) {
  // A list with nothing to search, filter or choose has no toolbar, and no gap where one would be.
  if (
    searchLabel === undefined &&
    filters === undefined &&
    columns.length === 0 &&
    selectedCount === 0
  ) {
    return null;
  }
  return (
    // One line of fields from `sm`: the search first and widest, the filters after it, "Clear"
    // while something narrows the list, and the column menu at the end. On a phone the search and
    // the "Filters" button share the first row.
    <div data-print="hide" className="flex flex-col gap-2 sm:flex-row sm:flex-wrap sm:items-center">
      <Narrowing table={table} searchLabel={searchLabel} filters={filters} />
      {columns.length === 0 ? null : <ColumnMenu columns={columns} />}
      {selectedCount > 0 ? (
        <div className="flex flex-wrap items-center gap-2">
          <span className="text-sm text-muted-foreground tabular-nums">
            {selectedCount} selected
          </span>
          {bulkActions}
        </div>
      ) : null}
    </div>
  );
}
