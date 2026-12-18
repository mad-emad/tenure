import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import type { Route } from "next";
import type { ReactNode } from "react";
import type { TableState } from "./use-table-state";

/** One column of a `DataTable` (05-architecture.md §7). */
export type DataTableColumn<T> = {
  id: string;
  header: string;
  cell: (row: T) => ReactNode;
  /** The API's sort key (API-58); the header becomes a sort button. */
  sortKey?: string;
  /** Numeric columns align to the end edge (UI-11). */
  align?: "start" | "end";
  /** May be hidden from the column menu; the first column never is. */
  hideable?: boolean;
  /**
   * Its place on a narrow card (UI-57): beside the primary line (`badge`), one of the two
   * label-and-value lines (`line`), or left for the detail (`hidden`). By default the first two
   * columns after the primary one are the lines.
   */
  card?: "badge" | "line" | "hidden";
  /**
   * A quiet remark about this row's value ("Leaving on 5 January"), or null. The table sets it
   * under the cell; a card gives it a line of its own under the name, so the badges beside the
   * name stay level with it.
   */
  note?: (row: T) => ReactNode;
};

/** One entry of a row's action menu (UI-41). */
export type RowAction = {
  label: string;
  onSelect: () => void;
  destructive?: boolean;
  disabled?: boolean;
};

/** A page of a list as the API returns it (API-57). */
export type PagedResponse<T> = { items: T[]; total: number; page: number; pageSize: number };

/** What `DataTable` reads from a generated list query. */
export type ListQuery<T> = {
  data: PagedResponse<T> | undefined;
  isPending: boolean;
  isError: boolean;
  error: unknown;
  refetch: () => unknown;
};

export type DataTableProps<T> = {
  columns: DataTableColumn<T>[];
  query: ListQuery<T>;
  table: TableState;
  /** The search box's accessible name; no search box without it. */
  searchLabel?: string;
  /** The filter controls of the toolbar (UI-39). */
  filters?: ReactNode;
  /** The `no-data` empty state: one sentence and the fixing action (UI-43). */
  /** What the empty list shows: a 32 px icon that names the records, the sentence, the action. */
  emptyState: { title: string; icon?: SolarIcon; action?: ReactNode };
  rowActions?: (row: T) => RowAction[];
  /** Up to two quick-action `IconButton`s before the menu (UI-41). */
  quickActions?: (row: T) => ReactNode;
  /** The record's name, for "Actions for <name>"; `name`, `displayName` or `title` by default. */
  rowName?: (row: T) => string;
  /** The row's detail page; its primary cell links there (UI-41). */
  rowHref?: (row: T) => Route;
  getRowId?: (row: T) => string;
  /** The `selectable` variant: bulk actions for the chosen rows. */
  selection?: { selected: string[]; onChange: (ids: string[]) => void; bulkActions: ReactNode };
};

/** The name of a record for labels, from its usual name fields. */
export function defaultRowName(row: unknown): string {
  if (typeof row === "object" && row !== null) {
    for (const key of ["name", "displayName", "title"]) {
      const value: unknown = Reflect.get(row, key);
      if (typeof value === "string" && value !== "") {
        return value;
      }
    }
  }
  return "this row";
}

export function defaultRowId(row: unknown): string {
  if (typeof row === "object" && row !== null && "id" in row && typeof row.id === "string") {
    return row.id;
  }
  return "";
}
