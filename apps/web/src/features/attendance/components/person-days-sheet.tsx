"use client";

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
import { PersonDays } from "./person-days";

type PersonDaysSheetProps = {
  employeeId: string;
  range: { from: string; to: string };
  onClose: () => void;
};

// One person's days of the chosen month (ATT-62, ATT-63 drill-down).
export function PersonDaysSheet({ employeeId, range, onClose }: PersonDaysSheetProps) {
  const attendance = useGetPersonAttendance(employeeId, range);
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
          {data === undefined ? null : <PersonDays attendance={data} />}
        </div>
      </SheetContent>
    </Sheet>
  );
}
