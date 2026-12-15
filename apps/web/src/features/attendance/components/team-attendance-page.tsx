"use client";

import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import { parseAsString, useQueryState } from "nuqs";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { Duration } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import {
  useListTeamAttendanceCorrections,
  useListTeamAttendanceDays,
} from "@/lib/api/generated/attendance/attendance";
import {
  ListTeamAttendanceCorrectionsStatus,
  type ListTeamAttendanceDaysItem,
} from "@/lib/api/generated/model";
import { formatTime } from "@/lib/format";
import { useSession } from "@/lib/session/session-provider";
import { percentageText, todayText } from "../attendance-display";
import { CorrectionLinks } from "./correction-links";
import { MonthSwitcher, useAttendanceMonth } from "./month-switcher";
import { PersonDaysSheet } from "./person-days-sheet";

function useColumns(): DataTableColumn<ListTeamAttendanceDaysItem>[] {
  const { organization } = useSession();
  const time = (instant: string) => formatTime(instant, organization.timeZone);
  return [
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
    { id: "today", header: "Today", card: "line", cell: (r) => todayText(r.today, time) },
    {
      id: "percentage",
      header: "Attendance",
      align: "end",
      card: "line",
      cell: (r) => percentageText(r.summary.percentage),
    },
    { id: "absent", header: "Absent", align: "end", hideable: true, cell: (r) => r.summary.absent },
    {
      id: "hours",
      header: "Hours",
      align: "end",
      hideable: true,
      cell: (r) => <Duration minutes={r.summary.totalWorkedMinutes} />,
    },
  ];
}

// My team's attendance (ATT-62): each direct report's state today, the month's summary, their days
// read-only in a sheet, and the corrections waiting for the manager.
export function TeamAttendancePage() {
  const month = useAttendanceMonth();
  const table = useTableState({ defaultSort: "name" });
  const team = useListTeamAttendanceDays({ ...table.params, ...month.range });
  const waiting = useListTeamAttendanceCorrections({
    status: ListTeamAttendanceCorrectionsStatus.waiting,
    pageSize: 10,
  });
  const [person, setPerson] = useQueryState(
    "person",
    parseAsString.withOptions({ history: "push" }),
  );
  const columns = useColumns();

  return (
    <Page>
      <PageHeader title="Team attendance" description="Your direct reports' days. Read-only." />
      <div className="flex flex-col gap-6">
        <DataTable
          columns={columns}
          query={team}
          table={table}
          searchLabel="Search your team"
          filters={<MonthSwitcher month={month} />}
          emptyState={{
            icon: UsersGroupRoundedIcon,
            title: "No one reports to you in this month.",
          }}
          getRowId={(r) => r.employeeId}
          rowActions={(r) => [{ label: "View days", onSelect: () => void setPerson(r.employeeId) }]}
        />
        <section aria-labelledby="waiting-heading" className="flex flex-col gap-4">
          <h2 id="waiting-heading" className="text-lg font-semibold">
            Corrections waiting for you
          </h2>
          <CorrectionLinks query={waiting} emptyTitle="Nothing is waiting for you." showName />
        </section>
      </div>
      {person !== null && (
        <PersonDaysSheet
          employeeId={person}
          range={month.range}
          onClose={() => void setPerson(null)}
        />
      )}
    </Page>
  );
}
