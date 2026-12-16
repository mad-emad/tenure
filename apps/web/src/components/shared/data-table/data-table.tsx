"use client";

import { RoundArrowLeftIcon } from "@solar-icons/react/linear/round-arrow-left";
import { DocumentIcon } from "@solar-icons/react/linear/document";
import {
  type ColumnDef,
  columnVisibilityFeature,
  functionalUpdate,
  type RowData,
  type RowSelectionState,
  rowSelectionFeature,
  tableFeatures,
  type Updater,
  useTable,
} from "@tanstack/react-table";
import { useMemo } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { CardSkeleton, TableSkeleton } from "@/components/shared/skeletons";
import { Button } from "@/components/ui/button";
import { useIsMobile } from "@/components/ui/use-is-mobile";
import { DataTableFooter } from "./data-table-footer";
import { CardList, DesktopTable, type RowView, type SelectAll } from "./data-table-views";
import { DataToolbar, type ToggleableColumn } from "./data-toolbar";
import { RowActions } from "./row-actions";
import { type DataTableProps, defaultRowId, defaultRowName } from "./types";

// The column type travels with the table, as the Departments example imports it (05-architecture.md §7).
export type { DataTableColumn } from "./types";

// TanStack Table keeps column visibility and row selection; paging, sorting, search and filters
// are the server's (UI-40, PERF-03) and live in the URL through `useTableState`.
const features = tableFeatures({ columnVisibilityFeature, rowSelectionFeature });

function toSelectionState(ids: string[]): RowSelectionState {
  return Object.fromEntries(ids.map((id) => [id, true]));
}

function useListTable<T extends RowData>(props: DataTableProps<T>) {
  const { columns, query, selection } = props;
  const getRowId = props.getRowId ?? defaultRowId;
  const definitions = useMemo<ColumnDef<typeof features, T>[]>(
    () =>
      columns.map((column, index) => ({
        id: column.id,
        header: column.header,
        enableHiding: index > 0 && column.hideable === true,
      })),
    [columns],
  );
  const rowSelection = toSelectionState(selection?.selected ?? []);
  return useTable({
    features,
    columns: definitions,
    data: query.data?.items ?? [],
    getRowId: (row) => getRowId(row),
    enableRowSelection: selection !== undefined,
    state: { rowSelection },
    onRowSelectionChange: (updater: Updater<RowSelectionState>) => {
      const next = functionalUpdate(updater, rowSelection);
      selection?.onChange(Object.keys(next).filter((id) => next[id] === true));
    },
  });
}

type ListTable<T extends RowData> = ReturnType<typeof useListTable<T>>;

function rowViews<T extends RowData>(props: DataTableProps<T>, table: ListTable<T>): RowView<T>[] {
  const nameOf = props.rowName ?? defaultRowName;
  return table.getRowModel().rows.map((row) => {
    const name = nameOf(row.original);
    const actions = props.rowActions?.(row.original) ?? [];
    return {
      id: row.id,
      original: row.original,
      name,
      href: props.rowHref?.(row.original),
      selected: row.getIsSelected(),
      toggleSelected: (selected: boolean) => row.toggleSelected(selected),
      actions: (
        <>
          {props.quickActions?.(row.original)}
          <RowActions name={name} actions={actions} />
        </>
      ),
    };
  });
}

function selectAllOf<T extends RowData>(
  props: DataTableProps<T>,
  table: ListTable<T>,
): SelectAll | undefined {
  if (props.selection === undefined) {
    return undefined;
  }
  let checked: boolean | "indeterminate" = table.getIsAllPageRowsSelected();
  if (!checked && table.getIsSomePageRowsSelected()) {
    checked = "indeterminate";
  }
  return { checked, toggle: (value) => table.toggleAllPageRowsSelected(value) };
}

// A table of a few columns fits any screen, so a menu to hide some of them is only one more
// control to read: the column menu is offered from this many columns up.
const columnMenuFrom = 7;

function toggleableColumns<T extends RowData>(table: ListTable<T>): ToggleableColumn[] {
  const columns = table.getAllLeafColumns();
  if (columns.length < columnMenuFrom) {
    return [];
  }
  return columns
    .filter((column) => column.getCanHide())
    .map((column) => ({
      id: column.id,
      header: typeof column.columnDef.header === "string" ? column.columnDef.header : column.id,
      visible: column.getIsVisible(),
      toggle: (visible: boolean) => column.toggleVisibility(visible),
    }));
}

function Body<T extends RowData>({
  props,
  table,
}: {
  props: DataTableProps<T>;
  table: ListTable<T>;
}) {
  const isMobile = useIsMobile();
  const { query, table: state } = props;
  const visibleIds = new Set(table.getVisibleLeafColumns().map((column) => column.id));
  const columns = props.columns.filter((column) => visibleIds.has(column.id));

  if (query.isError) {
    return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  }
  if (query.isPending) {
    return isMobile ? (
      <CardSkeleton />
    ) : (
      <TableSkeleton columns={columns.map((column) => column.header)} />
    );
  }
  if (query.data !== undefined && query.data.items.length === 0 && query.data.total > 0) {
    // A page past the end (an old bookmark, rows deleted meanwhile): the list is not empty.
    return (
      <EmptyState
        icon={DocumentIcon}
        title="This page is past the end of the list."
        action={
          <Button variant="outline" onClick={() => state.setPage(1)}>
            <RoundArrowLeftIcon aria-hidden className="rtl:rotate-180" />
            Go to the first page
          </Button>
        }
      />
    );
  }
  if (query.data === undefined || query.data.items.length === 0) {
    return state.narrowed ? (
      <EmptyState
        variant="no-results"
        title="Nothing matches the search or filters."
        onClearFilters={state.clearFilters}
      />
    ) : (
      <EmptyState
        icon={props.emptyState.icon}
        title={props.emptyState.title}
        action={props.emptyState.action}
      />
    );
  }
  const view = {
    columns,
    rows: rowViews(props, table),
    selectAll: selectAllOf(props, table),
    hasActions: props.rowActions !== undefined || props.quickActions !== undefined,
  };
  return isMobile ? (
    <CardList {...view} />
  ) : (
    <DesktopTable {...view} sort={state.sort} onSort={state.toggleSort} />
  );
}

// Every list of records (10-interface.md UI-39 to UI-42, UI-57): the toolbar, a bordered frame
// holding the table, cards, skeleton, empty or error state, and the paging footer.
export function DataTable<T extends RowData>(props: DataTableProps<T>) {
  const table = useListTable(props);
  const total = props.query.data?.total ?? 0;
  return (
    <div className="flex flex-col gap-4">
      <DataToolbar
        table={props.table}
        searchLabel={props.searchLabel}
        filters={props.filters}
        columns={toggleableColumns(table)}
        selectedCount={props.selection?.selected.length ?? 0}
        bulkActions={props.selection?.bulkActions}
      />
      <div className="overflow-hidden rounded-xl border">
        <Body props={props} table={table} />
      </div>
      {total > 0 ? <DataTableFooter table={props.table} total={total} /> : null}
    </div>
  );
}
