"use client";

import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { ClockCircleIcon } from "@solar-icons/react/linear/clock-circle";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { Duration } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { TagDot } from "@/components/shared/tag-dot";
import { Button } from "@/components/ui/button";
import { useListShifts } from "@/lib/api/generated/attendance/attendance";
import type { ListShiftsItem } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { shortTime, workingDaysText, zoneToday } from "../attendance-display";
import { DeleteShiftDialog } from "./delete-shift-dialog";
import { ShiftHistory } from "./shift-history";

const columns: DataTableColumn<ListShiftsItem>[] = [
  {
    id: "name",
    header: "Name",
    sortKey: "name",
    cell: (s) => (
      <span className="flex items-center gap-2">
        <TagDot color={s.color} />
        {s.name}
      </span>
    ),
  },
  {
    id: "hours",
    header: "Hours",
    sortKey: "startTime",
    cell: (s) => (
      <span className="tabular-nums">
        {shortTime(s.startTime)}–{shortTime(s.endTime)}
      </span>
    ),
  },
  { id: "days", header: "Working days", cell: (s) => workingDaysText(s.workingDays) },
  {
    id: "fullDay",
    header: "Full day",
    hideable: true,
    cell: (s) => <Duration minutes={s.fullDayMinutes} />,
  },
  {
    id: "people",
    header: "People",
    sortKey: "peopleCount",
    align: "end",
    cell: (s) => s.peopleCount,
  },
];

// Shifts and assignments (02-rules/shifts-and-holidays.md SHF-01 to SHF-25), in the Admin area.
export function ShiftsPage() {
  const router = useRouter();
  const { organization } = useSession();
  const table = useTableState({ defaultSort: "name" });
  const shifts = useListShifts(table.params);
  const [deleting, setDeleting] = useState<ListShiftsItem | null>(null);
  const addButton = (
    <Button asChild>
      <Link href={routes.admin.shiftNew}>
        <AddCircleIcon aria-hidden />
        Add shift
      </Link>
    </Button>
  );

  return (
    <Page>
      <PageHeader title="Shifts" actions={addButton} />
      <div className="flex flex-col gap-8">
        <DataTable
          columns={columns}
          query={shifts}
          table={table}
          searchLabel="Search shifts"
          emptyState={{ icon: ClockCircleIcon, title: "No shifts yet", action: addButton }}
          rowHref={(s) => routes.admin.shiftEdit(s.id)}
          rowActions={(s) => [
            { label: "Edit", onSelect: () => router.push(routes.admin.shiftEdit(s.id)) },
            { label: "Delete", onSelect: () => setDeleting(s), destructive: true },
          ]}
        />
        <ShiftHistory today={zoneToday(organization.timeZone)} />
      </div>
      {deleting !== null && (
        <DeleteShiftDialog shift={deleting} onClose={() => setDeleting(null)} />
      )}
    </Page>
  );
}
