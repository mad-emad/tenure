"use client";

import { CalendarXIcon, FilePenIcon } from "lucide-react";
import { useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { Button } from "@/components/ui/button";
import {
  useGetMyAttendance,
  useListMyAttendanceCorrections,
} from "@/lib/api/generated/attendance/attendance";
import type { DayResponse } from "@/lib/api/generated/model";
import { CheckInCard } from "./check-in-card";
import { CorrectionFormDialog } from "./correction-form-dialog";
import { CorrectionLinks } from "./correction-links";
import { DayList } from "./day-list";
import { MonthSwitcher, useAttendanceMonth } from "./month-switcher";
import { MyShift } from "./my-shift";
import { ShiftLine } from "./shift-line";
import { SummaryCards } from "./summary-cards";

// My attendance (02-rules/attendance.md ATT-61): today's check-in, the chosen month's days and
// summary, and the person's correction requests.
export function MyAttendancePage() {
  const month = useAttendanceMonth();
  const attendance = useGetMyAttendance(month.range);
  const corrections = useListMyAttendanceCorrections({ pageSize: 10 });
  const [correcting, setCorrecting] = useState<DayResponse | "new" | null>(null);

  if (attendance.isPending) {
    return <PageSkeleton />;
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
  const days = data.days.toReversed();
  return (
    <Page variant="wide">
      <PageHeader
        title="My attendance"
        actions={
          <Button variant="outline" onClick={() => setCorrecting("new")}>
            Request correction
          </Button>
        }
      />
      <div className="flex flex-col gap-6">
        <CheckInCard today={data.today} />
        <ShiftLine shift={data.shift} />
        <section aria-labelledby="month-heading" className="flex flex-col gap-4">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <h2 id="month-heading" className="text-lg font-semibold">
              Days
            </h2>
            <MonthSwitcher month={month} />
          </div>
          <SummaryCards summary={data.summary} />
          {days.length === 0 ? (
            <EmptyState icon={CalendarXIcon} title="No days to show in this month." />
          ) : (
            <DayList
              days={days}
              action={{
                label: "Request correction",
                icon: <FilePenIcon aria-hidden />,
                onSelect: setCorrecting,
                // Work on a weekend day or a holiday counts (SHF-41, ATT-25); only a full-day
                // leave day refuses a correction (ATT-51).
                appliesTo: (day) => day.status !== "leave",
              }}
            />
          )}
        </section>
        <section aria-labelledby="shift-heading" className="flex flex-col gap-4">
          <h2 id="shift-heading" className="text-lg font-semibold">
            My shift
          </h2>
          <MyShift />
        </section>
        <section aria-labelledby="corrections-heading" className="flex flex-col gap-4">
          <h2 id="corrections-heading" className="text-lg font-semibold">
            My corrections
          </h2>
          <CorrectionLinks query={corrections} emptyTitle="You have not requested a correction." />
        </section>
      </div>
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
