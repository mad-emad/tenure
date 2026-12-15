"use client";

import { PenNewSquareIcon } from "@solar-icons/react/linear/pen-new-square";
import { useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { CardNote, SectionCard } from "@/components/shared/section-card";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import {
  useGetMyAttendance,
  useListMyAttendanceCorrections,
} from "@/lib/api/generated/attendance/attendance";
import type { CurrentShiftResponse, DayResponse } from "@/lib/api/generated/model";
import { formatCount } from "@/lib/format";
import { CheckInCard } from "./check-in-card";
import { CorrectionFormDialog } from "./correction-form-dialog";
import { CorrectionLinks } from "./correction-links";
import { DayDialog } from "./day-dialog";
import { MonthOverview } from "./month-overview";
import { useAttendanceMonth } from "./month-switcher";
import { HolidaysCard, ShiftCard } from "./my-shift";

// My attendance (02-rules/attendance.md ATT-61, 10-interface.md UI-58): today's check-in, the
// chosen month as a calendar whose days open in a dialog, and a rail with the person's shift,
// holidays and correction requests. The grid is the home page's: a main column and, from `xl`, a
// rail; below `xl` the rail follows.
export function MyAttendancePage() {
  const month = useAttendanceMonth();
  const attendance = useGetMyAttendance(month.range);
  const [correcting, setCorrecting] = useState<DayResponse | "new" | null>(null);
  const [opened, setOpened] = useState<DayResponse | null>(null);

  const header = (
    <PageHeader
      title="My attendance"
      actions={
        <Button variant="outline" onClick={() => setCorrecting("new")}>
          <PenNewSquareIcon aria-hidden />
          Request correction
        </Button>
      }
    />
  );

  if (attendance.isPending) {
    return (
      <Page busy>
        {header}
        <AttendanceSkeleton />
      </Page>
    );
  }
  if (attendance.isError) {
    return (
      <Page>
        <PageHeader title="My attendance" />
        <ErrorState
          variant="page"
          error={attendance.error}
          onRetry={() => void attendance.refetch()}
        />
      </Page>
    );
  }

  const data = attendance.data;
  return (
    <Page>
      {header}
      <div className="grid grid-cols-1 gap-4 xl:grid-cols-3">
        <div className="flex min-w-0 flex-col gap-4 xl:col-span-2">
          <CheckInCard today={data.today} />
          <MonthOverview
            month={month}
            summary={data.summary}
            days={data.days}
            shift={data.shift}
            onOpenDay={setOpened}
          />
        </div>
        <Rail today={data.today.workDate} shift={data.shift} />
      </div>
      {opened !== null && (
        <DayDialog
          day={opened}
          shift={data.shift}
          onClose={() => setOpened(null)}
          onCorrect={(day) => {
            setOpened(null);
            setCorrecting(day);
          }}
        />
      )}
      {correcting !== null && (
        <CorrectionFormDialog
          day={correcting === "new" ? null : correcting}
          today={data.today.workDate}
          onClose={() => setCorrecting(null)}
        />
      )}
    </Page>
  );
}

// The rail: the shift and holidays share a row from `lg`, the corrections take a full one.
function Rail({ today, shift }: { today: string; shift: CurrentShiftResponse | null }) {
  const corrections = useListMyAttendanceCorrections({ pageSize: 10 });
  const total = corrections.data?.total ?? 0;
  return (
    <aside
      aria-label="Shift, holidays and corrections"
      className="grid min-w-0 grid-cols-1 content-start gap-4 lg:grid-cols-2 xl:grid-cols-1"
    >
      <ShiftCard current={shift} />
      <HolidaysCard today={today} />
      <div className="lg:col-span-2 xl:col-span-1">
        <SectionCard
          title="My corrections"
          icon={PenNewSquareIcon}
          action={
            total === 0 ? undefined : (
              <CardNote>{formatCount(total, "request", "requests")}</CardNote>
            )
          }
        >
          <CorrectionLinks
            query={corrections}
            variant="rows"
            emptyTitle="You have not requested a correction."
          />
        </SectionCard>
      </div>
    </aside>
  );
}

// While the month loads the header is already drawn, and placeholders take the room the cards
// will: today, the month, and the rail.
function AttendanceSkeleton() {
  return (
    <div aria-hidden className="grid grid-cols-1 gap-4 xl:grid-cols-3">
      <div className="flex min-w-0 flex-col gap-4 xl:col-span-2">
        <Skeleton className="h-28 w-full rounded-xl" />
        <Skeleton className="h-96 w-full rounded-xl" />
      </div>
      <div className="flex min-w-0 flex-col gap-4">
        <Skeleton className="h-40 w-full rounded-xl" />
        <Skeleton className="h-48 w-full rounded-xl" />
      </div>
    </div>
  );
}
