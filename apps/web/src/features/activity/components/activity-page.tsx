"use client";
import { HistoryIcon } from "@solar-icons/react/linear/history";
import { EmployeeFilter } from "@/components/shared/data-table/employee-filter";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { DatePicker } from "@/components/shared/date-fields";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { SelectFilter } from "@/components/shared/data-table/select-filter";
import { useTableState, type TableState } from "@/components/shared/data-table/use-table-state";
import { useListActivity, useListActivityFilters } from "@/lib/api/generated/activity/activity";
import type { ListActivityItem } from "@/lib/api/generated/model";
import { useEmployeeSearch } from "@/lib/api/use-employee-search";
import { ErrorState } from "@/components/shared/error-state";
import { ActivityEntry } from "./activity-entry";
import { describeEvent, readable } from "../format";

const columns: DataTableColumn<ListActivityItem>[] = [
  {
    id: "event",
    header: "Event",
    sortKey: "occurredAt",
    cell: (event) => <ActivityEntry event={event} />,
  },
];
function filterText(table: TableState, name: string) {
  const value = table.filters[name];
  return typeof value === "string" ? value : "";
}

function options(values: string[] = []) {
  return values.map((value) => ({ value, label: readable(value) }));
}
function ActivityFilters({ table }: { table: TableState }) {
  const query = useListActivityFilters();
  const actors = useEmployeeSearch(filterText(table, "actor") || null);
  if (query.isError)
    return <ErrorState variant="inline" error={query.error} onRetry={() => void query.refetch()} />;
  return (
    <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
      <SelectFilter
        label="Record type"
        allLabel="All types"
        options={options(query.data?.entityTypes)}
        value={filterText(table, "entityType")}
        onChange={(next) => table.setFilter("entityType", next)}
      />
      <SelectFilter
        label="Action"
        allLabel="All actions"
        options={options(query.data?.actions)}
        value={filterText(table, "action")}
        onChange={(next) => table.setFilter("action", next)}
      />
      <EmployeeFilter label="Actor" name="actor" table={table} search={actors} />
      <DatePicker
        label="From"
        value={filterText(table, "from") || null}
        onChange={(next) => table.setFilter("from", next)}
      />
      <DatePicker
        label="To"
        value={filterText(table, "to") || null}
        onChange={(next) => table.setFilter("to", next)}
      />
    </div>
  );
}

export function ActivityPage() {
  const table = useTableState({
    defaultSort: "-occurredAt",
    defaultPageSize: 50,
    filters: { entityType: {}, action: {}, actor: {}, from: {}, to: {} },
  });
  const query = useListActivity({ ...table.params });
  return (
    <Page>
      <PageHeader title="Audit trail" description="Review changes across the organization." />
      <DataTable
        columns={columns}
        table={table}
        query={query}
        rowName={describeEvent}
        searchLabel="Search by record name"
        filters={<ActivityFilters table={table} />}
        emptyState={{ icon: HistoryIcon, title: "No changes recorded yet." }}
      />
    </Page>
  );
}
