"use client";

import { Sun2Icon } from "@solar-icons/react/linear/sun-2";
import { useId, useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { SelectFilter } from "@/components/shared/data-table/select-filter";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DatePicker } from "@/components/shared/date-fields";
import { DateText, Duration } from "@/components/shared/format";
import { PersonPicker, type PersonOption } from "@/components/shared/person-picker";
import { StatusBadge } from "@/components/shared/status-badge";
import { TagDot } from "@/components/shared/tag-dot";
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
import { useListEmployees } from "@/lib/api/generated/people/people";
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

function TableSelect({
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
  return (
    <SelectFilter
      label={label}
      value={value(table, name)}
      onChange={(next) => table.setFilter(name, next)}
      options={options.map((option) => ({ value: option.id, label: option.name }))}
    />
  );
}

function PersonFilter({ table }: { table: Table }) {
  const labelId = useId();
  const [term, setTerm] = useState("");
  const [selected, setSelected] = useState<PersonOption | null>(null);
  const people = useListEmployees({ q: term, pageSize: 15 });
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
  const companies = useListCompanyOptions({ query: { enabled: !singlePerson } });
  const departments = useListDepartmentOptions({ query: { enabled: !singlePerson } });
  const policies = useListLeavePolicyOptions();
  return (
    <>
      <TableSelect
        table={table}
        name="leavePolicyId"
        label="Policy"
        options={policies.data ?? []}
      />
      {!singlePerson && (
        <>
          <TableSelect
            table={table}
            name="companyId"
            label="Company"
            options={companies.data ?? []}
          />
          <TableSelect
            table={table}
            name="departmentId"
            label="Department"
            options={departments.data ?? []}
          />
          <PersonFilter table={table} />
        </>
      )}
      {(["from", "to"] as const).map((key) => (
        <DatePicker
          key={key}
          label={key === "from" ? "From" : "Through"}
          value={value(table, key)}
          onChange={(next) => table.setFilter(key, next)}
        />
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
      emptyState={{ icon: Sun2Icon, title: "No leave requests yet." }}
      rowName={(row) => `${row.policy.name}, ${row.employee.name}`}
      rowHref={(row) => routes.leaveRequest(row.id)}
      filters={
        <div className="flex flex-wrap items-end gap-2">
          <TableSelect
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
