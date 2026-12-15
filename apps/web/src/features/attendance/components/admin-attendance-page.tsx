"use client";

import { CalendarMarkIcon } from "@solar-icons/react/linear/calendar-mark";
import { CalendarIcon } from "@solar-icons/react/linear/calendar";
import { parseAsString, useQueryState } from "nuqs";
import { useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { Duration } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { Button } from "@/components/ui/button";
import { useListAttendanceDays } from "@/lib/api/generated/attendance/attendance";
import type { ListAttendanceDaysItem } from "@/lib/api/generated/model";
import { useSession } from "@/lib/session/session-provider";
import { percentageText, zoneToday } from "../attendance-display";
import { CompanyFilter, DepartmentFilter } from "./org-unit-filters";
import { MarkFullDayDialog } from "./mark-full-day-dialog";
import { MonthSwitcher, useAttendanceMonth } from "./month-switcher";
import { PersonDaysSheet } from "./person-days-sheet";

const columns: DataTableColumn<ListAttendanceDaysItem>[] = [
  {
    id: "name",
    header: "Person",
    sortKey: "name",
    cell: (r) => (
      <span className="flex flex-col">
        <span className="font-medium">{r.name}</span>
        <span className="text-sm text-muted-foreground">{r.employeeNumber}</span>
      </span>
    ),
  },
  { id: "department", header: "Department", hideable: true, cell: (r) => r.departmentName ?? "–" },
  {
    id: "percentage",
    header: "Attendance",
    align: "end",
    card: "line",
    cell: (r) => percentageText(r.summary.percentage),
  },
  {
    id: "present",
    header: "Present",
    align: "end",
    hideable: true,
    cell: (r) => r.summary.present,
  },
  { id: "absent", header: "Absent", align: "end", hideable: true, cell: (r) => r.summary.absent },
  {
    id: "hours",
    header: "Hours",
    align: "end",
    card: "line",
    cell: (r) => <Duration minutes={r.summary.totalWorkedMinutes} />,
  },
];

// Organization attendance (ATT-63): everyone employed in the month, filterable by company and
// department, paged by person, with each person's summary and their days in a sheet. The page is
// in the Admin area, so its actions need no `can` flags; a day's edit follows the person's
// `can.edit` (never one's own record).
export function AdminAttendancePage() {
  const { organization } = useSession();
  const month = useAttendanceMonth();
  const table = useTableState({
    defaultSort: "name",
    filters: { companyId: {}, departmentId: {} },
  });
  const list = useListAttendanceDays({ ...table.params, ...month.range });
  const [person, setPerson] = useQueryState(
    "person",
    parseAsString.withOptions({ history: "push" }),
  );
  const [marking, setMarking] = useState(false);

  return (
    <Page>
      <PageHeader
        title="Attendance"
        tabs={<RouteTabs />}
        actions={
          <Button onClick={() => setMarking(true)}>
            <CalendarMarkIcon aria-hidden />
            Mark full day
          </Button>
        }
      />
      <DataTable
        columns={columns}
        query={list}
        table={table}
        searchLabel="Search people"
        filters={
          <>
            <MonthSwitcher month={month} />
            <CompanyFilter table={table} />
            <DepartmentFilter table={table} />
          </>
        }
        emptyState={{ icon: CalendarIcon, title: "No one was employed in this month." }}
        getRowId={(r) => r.employeeId}
        rowActions={(r) => [{ label: "View days", onSelect: () => void setPerson(r.employeeId) }]}
      />
      {person !== null && (
        <PersonDaysSheet
          employeeId={person}
          range={month.range}
          onClose={() => void setPerson(null)}
        />
      )}
      {marking && (
        <MarkFullDayDialog
          today={zoneToday(organization.timeZone)}
          onClose={() => setMarking(false)}
        />
      )}
    </Page>
  );
}
