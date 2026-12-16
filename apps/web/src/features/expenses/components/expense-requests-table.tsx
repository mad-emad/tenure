"use client";

import { BillListIcon } from "@solar-icons/react/linear/bill-list";
import { useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { FilterFrame, SelectFilter } from "@/components/shared/data-table/select-filter";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DatePicker } from "@/components/shared/date-fields";
import { DateText, Money } from "@/components/shared/format";
import { PersonPicker, type PersonOption } from "@/components/shared/person-picker";
import { StatusBadge } from "@/components/shared/status-badge";
import { useListDirectory, useListEmployees } from "@/lib/api/generated/people/people";
import {
  useListExpenseCategoryOptions,
  useListExpenseRequests,
  useListMyExpenseRequests,
  useListTeamExpenseRequests,
} from "@/lib/api/generated/expenses/expenses";
import { type ExpenseRequestListItem, ExpenseRequestStatus } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { ExpenseFigures } from "./expense-figures";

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
    id: "categories",
    header: "Categories",
    card: "hidden",
    cell: (row) => (
      <span className="text-muted-foreground">
        {row.categories.map((category) => category.name).join(", ")}
      </span>
    ),
  },
  {
    id: "submitted",
    header: "Submitted",
    sortKey: "submittedAt",
    card: "line",
    cell: (row) => <DateText value={row.submittedOn} />,
  },
  {
    id: "paid",
    header: "Paid on",
    card: "hidden",
    cell: (row) => (row.paidOn ? <DateText value={row.paidOn} /> : "—"),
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
];

const ownColumns = columns.filter((column) => column.id !== "employee");
const statuses = Object.values(ExpenseRequestStatus);
type Scope = "mine" | "team" | "organization";
type Table = ReturnType<typeof useTableState>;

function filterValue(table: Table, name: string) {
  const value = table.filters[name];
  return typeof value === "string" ? value : "";
}

function PersonFilter({ table, scope }: { table: Table; scope: "team" | "organization" }) {
  const [search, setSearch] = useState("");
  const [selected, setSelected] = useState<PersonOption | null>(null);
  const params = { q: search, pageSize: 15 };
  const directory = useListDirectory(params, { query: { enabled: scope === "team" } });
  const employees = useListEmployees(params, { query: { enabled: scope === "organization" } });
  const people = scope === "organization" ? employees : directory;
  const options = (people.data?.items ?? []).map((person) => ({
    id: person.id,
    displayName: person.name,
    pictureUrl: person.pictureUrl,
  }));
  const id = filterValue(table, "employeeId");
  return (
    <FilterFrame label="Person">
      {(control) => (
        <PersonPicker
          {...control}
          placeholder="Anyone"
          value={
            selected?.id === id ? selected : (options.find((person) => person.id === id) ?? null)
          }
          people={options}
          loading={people.isPending}
          onSearch={setSearch}
          onChange={(person) => {
            setSelected(person);
            table.setFilter("employeeId", person?.id ?? null);
          }}
        />
      )}
    </FilterFrame>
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
    <>
      <SelectFilter
        label="Status"
        value={filterValue(table, "status")}
        onChange={(next) => table.setFilter("status", next)}
        allLabel="All statuses"
        options={statuses.map((status) => ({
          value: status,
          label:
            status === ExpenseRequestStatus.approved && scope === "organization"
              ? "Approved, awaiting payment"
              : status.charAt(0).toUpperCase() + status.slice(1),
        }))}
      />
      <SelectFilter
        label="Category"
        value={filterValue(table, "categoryId")}
        onChange={(next) => table.setFilter("categoryId", next)}
        allLabel="All categories"
        options={(categories.data ?? []).map((category) => ({
          value: category.id,
          label: category.name,
        }))}
      />
      {(["from", "to"] as const).map((key) => (
        <DatePicker
          key={key}
          label={key === "from" ? "Submitted from" : "Submitted through"}
          value={filterValue(table, key)}
          onChange={(next) => table.setFilter(key, next)}
        />
      ))}
      {scope !== "mine" && !fixedPerson && <PersonFilter table={table} scope={scope} />}
    </>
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
  const list = (
    <DataTable
      columns={scope === "mine" || employeeId ? ownColumns : columns}
      query={query}
      table={table}
      searchLabel={scope === "mine" ? "Search request titles" : "Search titles or people"}
      emptyState={{ icon: BillListIcon, title: "No expense requests yet." }}
      rowName={(row) => row.title}
      rowHref={(row) => routes.expense(row.id)}
      filters={
        <ExpenseFilters table={table} scope={scope} fixedPerson={employeeId !== undefined} />
      }
    />
  );
  // The figures open the viewer's own page; a profile tab shows the list alone.
  if (scope !== "mine" || employeeId !== undefined) {
    return list;
  }
  return (
    <>
      <ExpenseFigures
        status={filterValue(table, "status")}
        onStatus={(next) => table.setFilter("status", next)}
      />
      {list}
    </>
  );
}
