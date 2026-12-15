"use client";
import { UserCrossRoundedIcon } from "@solar-icons/react/linear/user-cross-rounded";
import { ExitIcon } from "@solar-icons/react/linear/exit";
import { Logout2Icon } from "@solar-icons/react/linear/logout-2";
import { useState } from "react";
import { useRouter } from "next/navigation";
import { DateText } from "@/components/shared/format";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { Tabs, useTabParam } from "@/components/shared/url-tabs";
import { StatusBadge } from "@/components/shared/status-badge";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState, type TableState } from "@/components/shared/data-table/use-table-state";
import { SelectFilter } from "@/components/shared/data-table/select-filter";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import {
  useGetMyExit,
  useGetExit,
  useListExits,
  useGetExitCounts,
} from "@/lib/api/generated/exits/exits";
import {
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import { ExitTab, ExitKind, type ListExitsItem } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { ExitDetail } from "./exit-detail";
import { ExitForm } from "./exit-form";

export function MyResignation() {
  const query = useGetMyExit();
  const [creating, setCreating] = useState(false);
  if (query.isPending) return <PageSkeleton />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  const { current, history, canFileResignation, employmentEndDate } = query.data;
  return (
    <Page>
      <PageHeader
        title="My resignation"
        actions={
          canFileResignation ? (
            <Button onClick={() => setCreating(true)}>
              <ExitIcon aria-hidden />
              Submit resignation
            </Button>
          ) : undefined
        }
      />
      {employmentEndDate ? (
        <p>
          Last working day · <DateText value={employmentEndDate} />
        </p>
      ) : null}
      {current ? (
        <ExitDetail record={current} />
      ) : (
        <p className="text-muted-foreground">You have no pending resignation.</p>
      )}
      {history.map((entry) => (
        <Card key={entry.id}>
          <StatusBadge status={entry.status} />
          <p>
            Last working day · <DateText value={entry.lastWorkingDate} />
          </p>
          <p className="wrap-anywhere whitespace-pre-wrap">{entry.reason}</p>
          {entry.decidedAt ? (
            <p>
              Decision · <DateText value={entry.decidedAt} /> {entry.decisionNote}
            </p>
          ) : null}
        </Card>
      ))}
      {creating ? <ExitForm termination={false} close={() => setCreating(false)} /> : null}
    </Page>
  );
}
export function AdminExit({ id }: { id: string }) {
  const query = useGetExit(id);
  if (query.isPending) return <PageSkeleton />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  const { employee, kind } = query.data;
  return (
    <Page>
      <PageHeader
        title={employee.name}
        description={[
          kind === "termination" ? "Termination" : "Resignation",
          employee.employeeNumber,
          employee.companyName,
        ].join(" · ")}
      />
      <ExitDetail record={query.data} admin />
    </Page>
  );
}
const kinds = { resignation: "Resignation", termination: "Termination" };
const labels = {
  waiting: "Waiting",
  inExitProcess: "In exit process",
  exited: "Exited",
  rejected: "Rejected",
};
const sorts = {
  waiting: "lastWorkingDate",
  inExitProcess: "lastWorkingDate",
  exited: "-lastWorkingDate",
  rejected: "-submittedAt",
};
const columns: DataTableColumn<ListExitsItem>[] = [
  { id: "name", header: "Employee", cell: (row) => row.employee.name },
  { id: "kind", header: "Kind", cell: (row) => kinds[row.kind] },
  {
    id: "lastWorkingDate",
    header: "Last working day",
    sortKey: "lastWorkingDate",
    cell: (row) => <DateText value={row.lastWorkingDate} />,
  },
  {
    id: "submittedAt",
    header: "Submitted",
    sortKey: "submittedAt",
    cell: (row) => <DateText value={row.submittedAt} />,
  },
  {
    id: "status",
    header: "Status",
    card: "badge",
    cell: (row) => <StatusBadge status={row.status} />,
  },
];
function value(table: TableState, key: string) {
  const current = table.filters[key];
  return typeof current === "string" ? current : "";
}
function ExitFilters({ table }: { table: TableState }) {
  const departments = useListDepartmentOptions(),
    companies = useListCompanyOptions();
  return (
    <div className="grid gap-3 sm:grid-cols-3">
      <SelectFilter
        label="Kind"
        allLabel="All kinds"
        options={Object.values(ExitKind).map((key) => ({ value: key, label: kinds[key] }))}
        value={value(table, "kind")}
        onChange={(next) => table.setFilter("kind", next)}
      />
      <SelectFilter
        label="Company"
        allLabel="All companies"
        options={(companies.data ?? []).map((item) => ({ label: item.name, value: item.id }))}
        value={value(table, "companyId")}
        onChange={(next) => table.setFilter("companyId", next)}
      />
      <SelectFilter
        label="Department"
        allLabel="All departments"
        options={(departments.data ?? []).map((item) => ({ label: item.name, value: item.id }))}
        value={value(table, "departmentId")}
        onChange={(next) => table.setFilter("departmentId", next)}
      />
    </div>
  );
}
export function AdminExits() {
  const router = useRouter();
  const [creating, setCreating] = useState(false);
  const [selected, setSelected] = useTabParam("tab", "waiting");
  const tab = Object.values(ExitTab).find((key) => key === selected) ?? ExitTab.waiting;
  const table = useTableState({
    defaultSort: sorts[tab],
    filters: { companyId: {}, departmentId: {}, kind: {} },
  });
  const kind = Object.values(ExitKind).find((key) => key === table.filters["kind"]);
  const query = useListExits({ ...table.params, tab, kind });
  const counts = useGetExitCounts({
    q: table.q.trim() || undefined,
    companyId: value(table, "companyId") || undefined,
    departmentId: value(table, "departmentId") || undefined,
    kind,
  });
  return (
    <Page>
      <PageHeader
        title="Exits"
        actions={
          <Button onClick={() => setCreating(true)}>
            <UserCrossRoundedIcon aria-hidden />
            File termination
          </Button>
        }
      />
      <Tabs
        label="Exit status"
        tabs={Object.values(ExitTab).map((key) => ({
          value: key,
          label: labels[key],
          count: counts.data?.[key],
        }))}
        value={tab}
        onValueChange={setSelected}
      />
      <DataTable
        table={table}
        query={query}
        columns={columns}
        rowName={(row) => row.employee.name}
        rowHref={(row) => routes.admin.exit(row.id)}
        filters={<ExitFilters table={table} />}
        searchLabel="Search by employee name or number"
        emptyState={{ icon: Logout2Icon, title: "No exit requests in this tab." }}
      />
      {creating ? (
        <ExitForm
          termination
          close={() => setCreating(false)}
          onSaved={(id) => router.push(routes.admin.exit(id))}
        />
      ) : null}
    </Page>
  );
}
