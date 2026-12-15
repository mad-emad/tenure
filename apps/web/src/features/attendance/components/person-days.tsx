"use client";

import { CalendarXIcon } from "@solar-icons/react/linear/calendar-x";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import type { DayResponse, GetPersonAttendanceResponse } from "@/lib/api/generated/model";
import { DayList } from "./day-list";
import { EditDayDialog } from "./edit-day-dialog";
import { ShiftLine } from "./shift-line";
import { SummaryCards } from "./summary-cards";

// One person's shift, summary and days, newest first (ATT-60, ATT-62, ATT-63). "Edit day" appears
// only when the API's `can.edit` allows it: for Admins, and never on their own record (X-48).
export function PersonDays({ attendance }: { attendance: GetPersonAttendanceResponse }) {
  const [editing, setEditing] = useState<DayResponse | null>(null);
  return (
    <>
      <ShiftLine shift={attendance.shift} />
      <SummaryCards summary={attendance.summary} />
      {attendance.days.length === 0 ? (
        <EmptyState icon={CalendarXIcon} title="No days to show in this month." />
      ) : (
        <DayList
          days={attendance.days.toReversed()}
          action={
            attendance.can.edit
              ? {
                  label: "Edit day",
                  icon: <PenIcon aria-hidden />,
                  onSelect: setEditing,
                  appliesTo: (day) => day.status !== "leave",
                }
              : undefined
          }
        />
      )}
      {editing !== null && (
        <EditDayDialog
          employeeId={attendance.employeeId}
          name={attendance.name}
          day={editing}
          onClose={() => setEditing(null)}
        />
      )}
    </>
  );
}
