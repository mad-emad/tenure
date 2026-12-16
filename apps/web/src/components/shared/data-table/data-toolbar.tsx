"use client";

import { Columns3Icon } from "@solar-icons/react/linear/columns-3";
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
import { SearchInput } from "@/components/ui/input";
import { Sheet, SheetBody, SheetContent, SheetHeader, SheetTitle } from "@/components/ui/sheet";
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
    <SearchInput
      aria-label={label}
      placeholder={label}
      value={text}
      maxLength={100}
      className="w-full sm:w-56"
      onChange={(event) => {
        setText(event.target.value);
        table.setSearch(event.target.value);
      }}
    />
  );
}

// Below `sm` the filters move into a "Filters" button opening a bottom sheet (UI-39).
function FilterSheet({ count, children }: { count: number; children: ReactNode }) {
  const [open, setOpen] = useState(false);
  return (
    <>
      <Button variant="outline" className="sm:hidden" onClick={() => setOpen(true)}>
        <Tuning2Icon aria-hidden />
        Filters
        {count > 0 ? <Badge variant="secondary">{count}</Badge> : null}
      </Button>
      <Sheet open={open} onOpenChange={setOpen}>
        <SheetContent side="bottom">
          <SheetHeader>
            <SheetTitle>Filters</SheetTitle>
          </SheetHeader>
          <SheetBody>{children}</SheetBody>
        </SheetContent>
      </Sheet>
    </>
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
    // Filters carry their label above the field, so the row lines up on the fields' foot.
    <div data-print="hide" className="flex flex-col gap-2 sm:flex-row sm:flex-wrap sm:items-end">
      {searchLabel === undefined ? null : <SearchBox label={searchLabel} table={table} />}
      {filters === undefined ? null : (
        <>
          <div className="hidden flex-wrap items-end gap-2 sm:flex">{filters}</div>
          <FilterSheet count={table.activeFilterCount}>{filters}</FilterSheet>
        </>
      )}
      {columns.length === 0 ? null : (
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button variant="outline" className="sm:ms-auto">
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
      )}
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
