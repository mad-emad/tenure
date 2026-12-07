"use client";

import { ErrorState } from "@/components/shared/error-state";
import { Skeleton } from "@/components/ui/skeleton";
import { useGetPersonAttendance } from "@/lib/api/generated/attendance/attendance";
import { MonthSwitcher, useAttendanceMonth } from "./month-switcher";
import { PersonDays } from "./person-days";

// The Attendance tab of a person's private profile (01-product.md M13, D79): their shift, the
// chosen month's summary and days. The profile shows it to self and Admins; the person attendance
// endpoint still checks access, and only an Admin on someone else's record may edit a day.
export function AttendanceProfileTab({ employeeId }: { employeeId: string }) {
  const month = useAttendanceMonth();
  const attendance = useGetPersonAttendance(employeeId, month.range);

  return (
    <section aria-labelledby="attendance-tab-heading" className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 id="attendance-tab-heading" className="text-lg font-semibold">
          Attendance
        </h2>
        <MonthSwitcher month={month} />
      </div>
      {attendance.isPending ? <Skeleton className="h-64 w-full" /> : null}
      {attendance.isError ? (
        <ErrorState error={attendance.error} onRetry={() => void attendance.refetch()} />
      ) : null}
      {attendance.data === undefined ? null : <PersonDays attendance={attendance.data} />}
    </section>
  );
}
