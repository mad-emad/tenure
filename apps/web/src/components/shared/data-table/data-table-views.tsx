"use client";

import { ArrowDownIcon } from "@solar-icons/react/linear/arrow-down";
import { ArrowUpIcon } from "@solar-icons/react/linear/arrow-up";
import { SortVerticalIcon } from "@solar-icons/react/linear/sort-vertical";
import type { Route } from "next";
import Link from "next/link";
import type { ReactNode } from "react";
import { Checkbox } from "@/components/ui/checkbox";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { cn } from "@/lib/utils";
import { linkClasses } from "@/components/ui/focus";
import { parseSort } from "./table-codecs";
import type { DataTableColumn } from "./types";

/** One row as both layouts draw it. */
export type RowView<T> = {
  id: string;
  original: T;
  name: string;
  href: Route | undefined;
  selected: boolean;
  toggleSelected: (selected: boolean) => void;
  /** The quick actions and the action menu, or null when the row has none. */
  actions: ReactNode;
};

export type SelectAll = { checked: boolean | "indeterminate"; toggle: (checked: boolean) => void };

export type ViewProps<T> = {
  columns: DataTableColumn<T>[];
  rows: RowView<T>[];
  /** Present in the `selectable` variant. */
  selectAll: SelectAll | undefined;
  hasActions: boolean;
};

// The primary cell carries the row's real link; its `after` box stretches over the row so the
// whole row opens the detail while the link stays the one thing keyboards reach (UI-41).
function Primary({ href, children }: { href: Route | undefined; children: ReactNode }) {
  if (href === undefined) {
    return children;
  }
  return (
    <Link href={href} className={cn(linkClasses, "after:absolute after:inset-0")}>
      {children}
    </Link>
  );
}

// A column's remark under its cell.
function CellNote({ children }: { children: ReactNode }) {
  if (children === null || children === undefined || children === false) {
    return null;
  }
  return <div className="mt-0.5 text-xs text-muted-foreground">{children}</div>;
}

function sortIcon(active: boolean, descending: boolean) {
  if (!active) {
    return <SortVerticalIcon aria-hidden className="size-4 text-muted-foreground" />;
  }
  return descending ? (
    <ArrowDownIcon aria-hidden className="size-4" />
  ) : (
    <ArrowUpIcon aria-hidden className="size-4" />
  );
}

function HeaderCell<T>({
  column,
  sort,
  onSort,
}: {
  column: DataTableColumn<T>;
  sort: string;
  onSort: (key: string) => void;
}) {
  const align = column.align === "end" ? "text-end" : undefined;
  if (column.sortKey === undefined) {
    return <TableHead className={align}>{column.header}</TableHead>;
  }
  const sortKey = column.sortKey;
  const current = parseSort(sort);
  const active = current.key === sortKey;
  let ariaSort: "ascending" | "descending" | undefined;
  if (active) {
    ariaSort = current.descending ? "descending" : "ascending";
  }
  return (
    <TableHead className={align} aria-sort={ariaSort}>
      <button
        type="button"
        className={cn(
          "-mx-2 inline-flex h-8 items-center gap-1 rounded-md px-2 outline-none hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring",
          column.align === "end" && "flex-row-reverse",
        )}
        onClick={() => onSort(sortKey)}
      >
        {column.header}
        {sortIcon(active, current.descending)}
      </button>
    </TableHead>
  );
}

function SelectBox({
  label,
  checked,
  onChange,
}: {
  label: string;
  checked: boolean | "indeterminate";
  onChange: (checked: boolean) => void;
}) {
  return (
    <Checkbox
      aria-label={label}
      checked={checked}
      className="relative z-10"
      onCheckedChange={(value) => onChange(value === true)}
    />
  );
}

// From `md` up: real table markup with sortable headers (UI-40).
export function DesktopTable<T>({
  columns,
  rows,
  selectAll,
  hasActions,
  sort,
  onSort,
}: ViewProps<T> & { sort: string; onSort: (key: string) => void }) {
  return (
    <Table>
      <TableHeader>
        <TableRow>
          {selectAll === undefined ? null : (
            <TableHead className="w-10">
              <SelectBox
                label="Select all rows on this page"
                checked={selectAll.checked}
                onChange={selectAll.toggle}
              />
            </TableHead>
          )}
          {columns.map((column) => (
            <HeaderCell key={column.id} column={column} sort={sort} onSort={onSort} />
          ))}
          {hasActions ? (
            <TableHead className="w-px">
              <span className="sr-only">Actions</span>
            </TableHead>
          ) : null}
        </TableRow>
      </TableHeader>
      <TableBody>
        {rows.map((row) => (
          <TableRow
            key={row.id}
            data-state={row.selected ? "selected" : undefined}
            className="relative"
          >
            {selectAll === undefined ? null : (
              <TableCell>
                <SelectBox
                  label={`Select ${row.name}`}
                  checked={row.selected}
                  onChange={row.toggleSelected}
                />
              </TableCell>
            )}
            {columns.map((column, index) => (
              <TableCell
                key={column.id}
                className={column.align === "end" ? "text-end tabular-nums" : undefined}
              >
                {index === 0 ? (
                  <Primary href={row.href}>{column.cell(row.original)}</Primary>
                ) : (
                  column.cell(row.original)
                )}
                <CellNote>{column.note?.(row.original)}</CellNote>
              </TableCell>
            ))}
            {hasActions ? (
              <TableCell className="py-2">
                <div className="relative z-10 flex items-center justify-end gap-1">
                  {row.actions}
                </div>
              </TableCell>
            ) : null}
          </TableRow>
        ))}
      </TableBody>
    </Table>
  );
}

/** Which columns a card shows where (UI-57). */
function cardSlots<T>(columns: DataTableColumn<T>[]) {
  const [primary, ...others] = columns;
  const badges = others.filter((column) => column.card === "badge");
  const lines = others
    .filter((column) => column.card === "line" || column.card === undefined)
    .slice(0, 2);
  return { primary, badges, lines };
}

/** The remarks of a row's columns, in column order. */
function rowNotes<T>(columns: DataTableColumn<T>[], row: T): { id: string; note: ReactNode }[] {
  return columns
    .map((column) => ({ id: column.id, note: column.note?.(row) ?? null }))
    .filter((entry) => entry.note !== null && entry.note !== false);
}

function CardDetails<T>({ columns, row }: { columns: DataTableColumn<T>[]; row: T }) {
  const { lines } = cardSlots(columns);
  const notes = rowNotes(columns, row);
  if (lines.length === 0 && notes.length === 0) {
    return null;
  }
  return (
    <div className="flex min-w-0 flex-col gap-2">
      {notes.map((entry) => (
        <div key={entry.id} className="text-xs text-muted-foreground">
          {entry.note}
        </div>
      ))}
      {lines.length === 0 ? null : (
        <dl className="grid grid-cols-[auto_minmax(0,1fr)] gap-x-4 gap-y-1 text-sm">
          {lines.map((column) => (
            <div key={column.id} className="contents">
              <dt className="text-muted-foreground">{column.header}</dt>
              <dd className="line-clamp-2 min-w-0 text-end wrap-anywhere tabular-nums">
                {column.cell(row)}
              </dd>
            </div>
          ))}
        </dl>
      )}
    </div>
  );
}

// Below `md`: one card per row. Its first line holds the tick box, the primary cell, the badges
// and the row's actions, all centred on one level; under it come the remarks and up to two lines
// with the label at the start and the value at the end, so a card fills its width. The labels
// stay in the text because the header row is gone (UI-57).
export function CardList<T>({ columns, rows, selectAll, hasActions }: ViewProps<T>) {
  const { primary, badges } = cardSlots(columns);
  return (
    <div className="flex flex-col">
      {selectAll === undefined ? null : (
        <div className="flex items-center gap-3 border-b px-4 py-3 text-sm text-muted-foreground">
          <SelectBox
            label="Select all rows on this page"
            checked={selectAll.checked}
            onChange={selectAll.toggle}
          />
          Select all
        </div>
      )}
      <ul className="flex flex-col divide-y">
        {rows.map((row) => (
          <li
            key={row.id}
            data-state={row.selected ? "selected" : undefined}
            className="relative flex flex-col gap-2 p-4 data-[state=selected]:bg-muted"
          >
            <div className="flex min-h-8 min-w-0 items-center gap-3">
              {selectAll === undefined ? null : (
                <SelectBox
                  label={`Select ${row.name}`}
                  checked={row.selected}
                  onChange={row.toggleSelected}
                />
              )}
              {primary === undefined ? null : (
                <div className="min-w-0 flex-1 font-medium wrap-anywhere">
                  <Primary href={row.href}>{primary.cell(row.original)}</Primary>
                </div>
              )}
              {badges.map((column) => (
                <span key={column.id} className="shrink-0">
                  {column.cell(row.original)}
                </span>
              ))}
              {hasActions ? (
                <div className="relative z-10 -my-0.5 -me-2 flex shrink-0 items-center gap-1">
                  {row.actions}
                </div>
              ) : null}
            </div>
            <CardDetails columns={columns} row={row.original} />
          </li>
        ))}
      </ul>
    </div>
  );
}
