"use client";

import { ClipboardCheckIcon } from "@solar-icons/react/linear/clipboard-check";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { StatusBadge } from "@/components/shared/status-badge";
import { Tabs } from "@/components/shared/url-tabs";
import { useListAttendanceCorrections } from "@/lib/api/generated/attendance/attendance";
import {
  type CorrectionListItem,
  ListAttendanceCorrectionsStatus,
} from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";

const columns: DataTableColumn<CorrectionListItem>[] = [
  {
    id: "name",
    header: "Person",
    sortKey: "name",
    cell: (c) =>
      c.employmentEndsOn === null ? (
        c.employee.name
      ) : (
        <span className="flex flex-col">
          <span>{c.employee.name}</span>
          <span className="text-sm text-muted-foreground">
            Employment ends on <DateText value={c.employmentEndsOn} />
          </span>
        </span>
      ),
  },
  { id: "status", header: "Status", card: "badge", cell: (c) => <StatusBadge status={c.status} /> },
  { id: "date", header: "Work date", sortKey: "date", cell: (c) => <DateText value={c.date} /> },
  {
    id: "proposed",
    header: "Proposed",
    cell: (c) => (
      <span className="tabular-nums">
        <DateText value={c.proposedCheckIn.at} show="time" />–
        <DateText value={c.proposedCheckOut.at} show="time" />
      </span>
    ),
  },
  {
    id: "createdAt",
    header: "Requested",
    sortKey: "createdAt",
    hideable: true,
    cell: (c) => <DateText value={c.createdAt} show="dateTime" />,
  },
];

const statusTabs = [
  { value: "all", label: "All" },
  { value: ListAttendanceCorrectionsStatus.waiting, label: "Waiting" },
  { value: ListAttendanceCorrectionsStatus.approved, label: "Approved" },
  { value: ListAttendanceCorrectionsStatus.rejected, label: "Rejected" },
];

// Every attendance correction (ATT-57), newest first; a row opens the correction's record, where
// an Admin decides it.
export function AdminCorrectionsPage() {
  const table = useTableState({ defaultSort: "-createdAt", filters: { status: {} } });
  const corrections = useListAttendanceCorrections(table.params);
  const status = table.filters["status"];

  return (
    <Page>
      <PageHeader title="Attendance" tabs={<RouteTabs />} />
      <div className="flex flex-col gap-4">
        <Tabs
          label="Status"
          tabs={statusTabs}
          value={typeof status === "string" ? status : "all"}
          onValueChange={(value) => table.setFilter("status", value === "all" ? null : value)}
        />
        <DataTable
          columns={columns}
          query={corrections}
          table={table}
          searchLabel="Search corrections"
          emptyState={{ icon: ClipboardCheckIcon, title: "No corrections yet." }}
          rowName={(c) => `${c.employee.name}, ${c.date}`}
          rowHref={(c) => routes.attendanceCorrection(c.id)}
        />
      </div>
    </Page>
  );
}
