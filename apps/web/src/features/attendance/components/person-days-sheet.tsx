"use client";

import { PencilIcon } from "lucide-react";
import { useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useGetPersonAttendance } from "@/lib/api/generated/attendance/attendance";
import type { DayResponse } from "@/lib/api/generated/model";
import { DayList } from "./day-list";
import { EditDayDialog } from "./edit-day-dialog";
import { ShiftLine } from "./shift-line";
import { SummaryCards } from "./summary-cards";

type PersonDaysSheetProps = {
  employeeId: string;
  range: { from: string; to: string };
  onClose: () => void;
};

// One person's days of the chosen month (ATT-62, ATT-63 drill-down). "Edit day" appears only when
// the API's `can.edit` allows it, which it does for Admins and never on their own record.
export function PersonDaysSheet({ employeeId, range, onClose }: PersonDaysSheetProps) {
  const attendance = useGetPersonAttendance(employeeId, range);
  const [editing, setEditing] = useState<DayResponse | null>(null);
  const data = attendance.data;

  return (
    <Sheet open onOpenChange={(open) => (open ? undefined : onClose())}>
      <SheetContent className="w-full sm:max-w-3xl">
        <SheetHeader>
          <SheetTitle>{data?.name ?? "Attendance"}</SheetTitle>
          <SheetDescription>{data?.employeeNumber ?? "Days of the month"}</SheetDescription>
        </SheetHeader>
        <div className="flex flex-col gap-4 px-6 pb-6">
          {attendance.isPending ? <Skeleton className="h-64 w-full" /> : null}
          {attendance.isError ? (
            <ErrorState error={attendance.error} onRetry={() => void attendance.refetch()} />
          ) : null}
          {data === undefined ? null : (
            <>
              <ShiftLine shift={data.shift} />
              <SummaryCards summary={data.summary} />
              {data.days.length === 0 ? (
                <p className="text-sm text-muted-foreground">No days to show in this month.</p>
              ) : (
                <DayList
                  days={data.days.toReversed()}
                  action={
                    data.can.edit
                      ? {
                          label: "Edit day",
                          icon: <PencilIcon aria-hidden />,
                          onSelect: setEditing,
                          appliesTo: (day) => day.status !== "leave",
                        }
                      : undefined
                  }
                />
              )}
            </>
          )}
        </div>
        {editing !== null && data !== undefined && (
          <EditDayDialog
            employeeId={employeeId}
            name={data.name}
            day={editing}
            onClose={() => setEditing(null)}
          />
        )}
      </SheetContent>
    </Sheet>
  );
}
