"use client";

import { AltArrowLeftIcon } from "@solar-icons/react/linear/alt-arrow-left";
import { AltArrowRightIcon } from "@solar-icons/react/linear/alt-arrow-right";
import { CalendarRangeIcon } from "@solar-icons/react/linear/calendar-range";
import { parseAsString, useQueryState } from "nuqs";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { IconButton } from "@/components/ui/icon-button";
import { Skeleton } from "@/components/ui/skeleton";
import { useGetTeamOverview } from "@/lib/api/generated/dashboard/dashboard";
import { useGetTeamLeaveCalendar } from "@/lib/api/generated/leave/leave";
import { formatMonth } from "@/lib/format";
import { CalendarGrid, CalendarLegend } from "./calendar-grid";
import { calendarRows, datesBetween, monthRange, shiftMonth } from "../team-calendar";

// The team calendar (DASH-34): a month of the direct reports' approved leave, their waiting
// leave as "requested", and the holidays of each report's shift. Nothing else is on it.
export function TeamCalendarPage() {
  const overview = useGetTeamOverview();
  const [month, setMonth] = useQueryState("month", parseAsString.withOptions({ history: "push" }));

  if (overview.isPending) {
    return <PageSkeleton />;
  }
  if (overview.isError) {
    return (
      <Page>
        <PageHeader title="Team calendar" />
        <ErrorState variant="page" error={overview.error} onRetry={() => void overview.refetch()} />
      </Page>
    );
  }
  const today = overview.data.today;
  const range = monthRange(month, today);
  const move = (delta: number) => {
    const next = shiftMonth(range.month, delta);
    void setMonth(next === today.slice(0, 7) ? null : next);
  };
  return (
    <Page>
      <PageHeader
        title="Team calendar"
        description="Who is away this month, and which days are holidays."
      />
      <Card flush className="gap-0 overflow-hidden pb-2">
        <div className="flex flex-col gap-4 p-4 md:px-6 md:py-5">
          <div className="flex items-center justify-between gap-2">
            <h2 aria-live="polite" className="text-lg font-semibold tabular-nums">
              {formatMonth(range.month)}
            </h2>
            <div className="flex items-center gap-1">
              {range.month === today.slice(0, 7) ? null : (
                <Button variant="ghost" onClick={() => void setMonth(null)}>
                  Today
                </Button>
              )}
              <IconButton label="Previous month" variant="outline" onClick={() => move(-1)}>
                <AltArrowLeftIcon aria-hidden className="rtl:rotate-180" />
              </IconButton>
              <IconButton label="Next month" variant="outline" onClick={() => move(1)}>
                <AltArrowRightIcon aria-hidden className="rtl:rotate-180" />
              </IconButton>
            </div>
          </div>
          <CalendarLegend />
        </div>
        <MonthCalendar
          members={overview.data.members.map((member) => member.person)}
          range={range}
          today={today}
        />
      </Card>
    </Page>
  );
}

function MonthCalendar({
  members,
  range,
  today,
}: {
  members: { id: string; name: string; pictureUrl: string | null }[];
  range: { month: string; from: string; to: string };
  today: string;
}) {
  const calendar = useGetTeamLeaveCalendar({ from: range.from, to: range.to });
  if (calendar.isPending) {
    return <Skeleton className="mx-4 mb-4 h-60 md:mx-6 md:mb-6" />;
  }
  if (calendar.isError) {
    return <ErrorState error={calendar.error} onRetry={() => void calendar.refetch()} />;
  }
  const rows = calendarRows(members, calendar.data);
  if (rows.length === 0) {
    return <EmptyState icon={CalendarRangeIcon} title="No one reports to you this month." />;
  }
  return (
    <CalendarGrid
      label={`Team calendar, ${formatMonth(range.month)}`}
      dates={datesBetween(range.from, range.to)}
      rows={rows}
      today={today}
    />
  );
}
