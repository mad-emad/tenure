"use client";

import { useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText, Money } from "@/components/shared/format";
import { PersonPicker, type PersonOption } from "@/components/shared/person-picker";
import { StatusBadge } from "@/components/shared/status-badge";
import { Input } from "@/components/ui/input";
import { useListDirectory } from "@/lib/api/generated/people/people";
import {
  useListExpenseCategoryOptions,
  useListExpenseRequests,
  useListMyExpenseRequests,
  useListTeamExpenseRequests,
} from "@/lib/api/generated/expenses/expenses";
import { type ExpenseRequestListItem, ExpenseRequestStatus } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";

const columns: DataTableColumn<ExpenseRequestListItem>[] = [
  {
    id: "title",
    header: "Request",
    cell: (row) => <span className="break-words">{row.title}</span>,
  },
  {
    id: "employee",
    header: "Person",
    cell: (row) => (
      <div className="flex flex-col break-words">
        {row.employee.name}
        {row.employmentEndsOn && (
          <span className="text-sm text-muted-foreground">
            Employment ends on <DateText value={row.employmentEndsOn} />
          </span>
        )}
      </div>
    ),
  },
  {
    id: "status",
    header: "Status",
    sortKey: "status",
    card: "badge",
    cell: (row) => <StatusBadge status={row.status} />,
  },
  {
    id: "total",
    header: "Total",
    sortKey: "total",
    align: "end",
    card: "line",
    cell: (row) => <Money amount={row.total} />,
  },
  {
    id: "submitted",
    header: "Submitted",
    sortKey: "submittedAt",
    cell: (row) => <DateText value={row.submittedOn} />,
  },
  {
    id: "categories",
    header: "Categories",
    hideable: true,
    cell: (row) => row.categories.map((category) => category.name).join(", "),
  },
  {
    id: "paid",
    header: "Paid on",
    hideable: true,
    cell: (row) => (row.paidOn ? <DateText value={row.paidOn} /> : "—"),
  },
];

const ownColumns = columns.filter((column) => column.id !== "employee");
const statuses = Object.values(ExpenseRequestStatus);
type Scope = "mine" | "team" | "organization";
type Table = ReturnType<typeof useTableState>;

function filterValue(table: Table, name: string) {
  const value = table.filters[name];
  return typeof value === "string" ? value : "";
}

function PersonFilter({ table }: { table: Table }) {
  const [search, setSearch] = useState("");
  const [selected, setSelected] = useState<PersonOption | null>(null);
  const people = useListDirectory({ q: search, pageSize: 15 });
  const options = (people.data?.items ?? []).map((person) => ({
    id: person.id,
    displayName: person.name,
    pictureUrl: person.pictureUrl,
  }));
  const id = filterValue(table, "employeeId");
  return (
    <PersonPicker
      aria-label="Filter by person"
      value={selected?.id === id ? selected : (options.find((person) => person.id === id) ?? null)}
      people={options}
      loading={people.isPending}
      onSearch={setSearch}
      onChange={(person) => {
        setSelected(person);
        table.setFilter("employeeId", person?.id ?? null);
      }}
    />
  );
}

function ExpenseFilters({
  table,
  scope,
  fixedPerson,
}: {
  table: Table;
  scope: Scope;
  fixedPerson: boolean;
}) {
  const categories = useListExpenseCategoryOptions();
  return (
    <div className="grid gap-3 sm:grid-cols-2">
      <label className="grid gap-1 text-sm">
        Status
        <select
          className="h-9 rounded-md border bg-background px-2"
          value={filterValue(table, "status")}
          onChange={(event) => table.setFilter("status", event.target.value || null)}
        >
          <option value="">All statuses</option>
          {statuses.map((status) => (
            <option key={status} value={status}>
              {status === ExpenseRequestStatus.approved && scope === "organization"
                ? "Approved, awaiting payment"
                : status.charAt(0).toUpperCase() + status.slice(1)}
            </option>
          ))}
        </select>
      </label>
      <label className="grid gap-1 text-sm">
        Category
        <select
          className="h-9 rounded-md border bg-background px-2"
          value={filterValue(table, "categoryId")}
          onChange={(event) => table.setFilter("categoryId", event.target.value || null)}
        >
          <option value="">All categories</option>
          {categories.data?.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </select>
      </label>
      {(["from", "to"] as const).map((key) => (
        <label className="grid gap-1 text-sm" key={key}>
          {key === "from" ? "Submitted from" : "Submitted through"}
          <Input
            type="date"
            value={filterValue(table, key)}
            onChange={(event) => table.setFilter(key, event.target.value || null)}
          />
        </label>
      ))}
      {scope !== "mine" && !fixedPerson && <PersonFilter table={table} />}
    </div>
  );
}

export function ExpenseRequestsTable({ scope, employeeId }: { scope: Scope; employeeId?: string }) {
  const table = useTableState({
    defaultSort: "-submittedAt",
    filters: {
      status: {},
      categoryId: {},
      from: {},
      to: {},
      ...(scope !== "mine" && !employeeId ? { employeeId: {} } : {}),
    },
  });
  const status = statuses.find((value) => value === table.filters["status"]);
  const params = { ...table.params, status };
  const person = {
    ...params,
    employeeId: employeeId ?? (filterValue(table, "employeeId") || undefined),
  };
  const mine = useListMyExpenseRequests(params, { query: { enabled: scope === "mine" } });
  const team = useListTeamExpenseRequests(person, { query: { enabled: scope === "team" } });
  const organization = useListExpenseRequests(person, {
    query: { enabled: scope === "organization" },
  });
  const query = scope === "mine" ? mine : scope === "team" ? team : organization;
  return (
    <DataTable
      columns={scope === "mine" || employeeId ? ownColumns : columns}
      query={query}
      table={table}
      searchLabel={scope === "mine" ? "Search request titles" : "Search titles or people"}
      emptyState={{ title: "No expense requests yet." }}
      rowName={(row) => row.title}
      rowHref={(row) => routes.expense(row.id)}
      filters={
        <ExpenseFilters table={table} scope={scope} fixedPerson={employeeId !== undefined} />
      }
    />
  );
}
