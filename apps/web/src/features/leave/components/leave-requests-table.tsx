"use client";

import { useId, useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText, Duration } from "@/components/shared/format";
import { PersonPicker, type PersonOption } from "@/components/shared/person-picker";
import { StatusBadge } from "@/components/shared/status-badge";
import { TagDot } from "@/components/shared/tag-dot";
import { Input } from "@/components/ui/input";
import {
  useListLeavePolicyOptions,
  useListLeaveRequests,
  useListMyLeaveRequests,
} from "@/lib/api/generated/leave/leave";
import { LeaveRequestStatus, type RequestListItem } from "@/lib/api/generated/model";
import {
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import { useListDirectory } from "@/lib/api/generated/people/people";
import { routes } from "@/lib/routes";

const columns: DataTableColumn<RequestListItem>[] = [
  {
    id: "name",
    header: "Person",
    sortKey: "name",
    cell: (row) => (
      <span className="grid gap-1 break-words">
        {row.employee.name}
        {row.employmentEndsOn && (
          <span className="text-sm text-muted-foreground">
            Employment ends on <DateText value={row.employmentEndsOn} />
          </span>
        )}
      </span>
    ),
  },
  {
    id: "policy",
    header: "Policy",
    cell: (row) => (
      <span className="flex items-center gap-2">
        <TagDot color={row.policy.color} />{" "}
        <span className="min-w-0 break-words">{row.policy.name}</span>
      </span>
    ),
  },
  {
    id: "dates",
    header: "Dates",
    sortKey: "firstDay",
    card: "line",
    cell: (row) => <DateText value={row.startDate} end={row.endDate} show="range" />,
  },
  {
    id: "days",
    header: "Days",
    align: "end",
    card: "line",
    cell: (row) => <Duration days={row.days} />,
  },
  {
    id: "status",
    header: "Status",
    card: "badge",
    cell: (row) => <StatusBadge status={row.status} />,
  },
  {
    id: "submitted",
    header: "Submitted",
    sortKey: "createdAt",
    hideable: true,
    cell: (row) => <DateText value={row.createdAt} />,
  },
];
const ownColumns = columns.filter((column) => column.id !== "name");
const statuses = Object.values(LeaveRequestStatus);
type Table = ReturnType<typeof useTableState>;

function value(table: Table, key: string) {
  const current = table.filters[key];
  return typeof current === "string" ? current : "";
}

function SelectFilter({
  table,
  name,
  label,
  options,
}: {
  table: Table;
  name: string;
  label: string;
  options: { id: string; name: string }[];
}) {
  const id = useId();
  return (
    <div className="grid gap-1 text-sm">
      <label htmlFor={id}>{label}</label>
      <select
        id={id}
        className="h-9 rounded-md border bg-background px-2"
        value={value(table, name)}
        onChange={(event) => table.setFilter(name, event.target.value || null)}
      >
        <option value="">All</option>
        {options.map((option) => (
          <option key={option.id} value={option.id}>
            {option.name}
          </option>
        ))}
      </select>
    </div>
  );
}

function PersonFilter({ table }: { table: Table }) {
  const labelId = useId();
  const [term, setTerm] = useState("");
  const [selected, setSelected] = useState<PersonOption | null>(null);
  const people = useListDirectory({ q: term, pageSize: 15 });
  const options = (people.data?.items ?? []).map((person) => ({
    id: person.id,
    displayName: person.name,
    pictureUrl: person.pictureUrl,
  }));
  const id = value(table, "employeeId");
  return (
    <div className="grid gap-1 text-sm">
      <span id={labelId}>Person</span>
      <PersonPicker
        aria-labelledby={labelId}
        people={options}
        onSearch={setTerm}
        loading={people.isPending}
        value={
          selected?.id === id ? selected : (options.find((person) => person.id === id) ?? null)
        }
        onChange={(person) => {
          setSelected(person);
          table.setFilter("employeeId", person?.id ?? null);
        }}
      />
    </div>
  );
}

function OrganizationFilters({ table, singlePerson }: { table: Table; singlePerson: boolean }) {
  const datePrefix = useId();
  const companies = useListCompanyOptions({ query: { enabled: !singlePerson } });
  const departments = useListDepartmentOptions({ query: { enabled: !singlePerson } });
  const policies = useListLeavePolicyOptions();
  return (
    <>
      <SelectFilter
        table={table}
        name="leavePolicyId"
        label="Policy"
        options={policies.data ?? []}
      />
      {!singlePerson && (
        <>
          <SelectFilter
            table={table}
            name="companyId"
            label="Company"
            options={companies.data ?? []}
          />
          <SelectFilter
            table={table}
            name="departmentId"
            label="Department"
            options={departments.data ?? []}
          />
          <PersonFilter table={table} />
        </>
      )}
      {(["from", "to"] as const).map((key) => (
        <div key={key} className="grid gap-1 text-sm">
          <label htmlFor={`${datePrefix}-${key}`}>{key === "from" ? "From" : "Through"}</label>
          <Input
            id={`${datePrefix}-${key}`}
            type="date"
            value={value(table, key)}
            onChange={(event) => table.setFilter(key, event.target.value || null)}
          />
        </div>
      ))}
    </>
  );
}

export function LeaveRequestsTable({
  organization = false,
  employeeId,
}: {
  organization?: boolean;
  employeeId?: string;
}) {
  const singlePerson = employeeId !== undefined;
  const table = useTableState({
    defaultSort: organization ? "-firstDay" : "-createdAt",
    filters: {
      status: {},
      ...(organization
        ? singlePerson
          ? { leavePolicyId: {}, from: {}, to: {} }
          : { leavePolicyId: {}, companyId: {}, departmentId: {}, employeeId: {}, from: {}, to: {} }
        : {}),
    },
  });
  const status = statuses.find((item) => item === table.filters["status"]);
  const params = { ...table.params, status, ...(singlePerson ? { employeeId } : {}) };
  const all = useListLeaveRequests(params, { query: { enabled: organization } });
  const mine = useListMyLeaveRequests(params, { query: { enabled: !organization } });
  return (
    <DataTable
      columns={organization && !singlePerson ? columns : ownColumns}
      query={organization ? all : mine}
      table={table}
      searchLabel={organization && !singlePerson ? "Search people" : "Search requests"}
      emptyState={{ title: "No leave requests yet." }}
      rowName={(row) => `${row.policy.name}, ${row.employee.name}`}
      rowHref={(row) => routes.leaveRequest(row.id)}
      filters={
        <div className="flex flex-wrap items-end gap-2">
          <SelectFilter
            table={table}
            name="status"
            label="Status"
            options={statuses.map((id) => ({ id, name: id.charAt(0).toUpperCase() + id.slice(1) }))}
          />
          {organization && <OrganizationFilters table={table} singlePerson={singlePerson} />}
        </div>
      }
    />
  );
}
