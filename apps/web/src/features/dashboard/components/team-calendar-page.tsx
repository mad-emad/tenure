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
        description="Your direct reports' leave and holidays."
        actions={
          <div className="flex items-center gap-1">
            <IconButton label="Previous month" variant="outline" onClick={() => move(-1)}>
              <AltArrowLeftIcon aria-hidden className="rtl:rotate-180" />
            </IconButton>
            <p aria-live="polite" className="min-w-36 text-center font-medium tabular-nums">
              {formatMonth(range.month)}
            </p>
            <IconButton label="Next month" variant="outline" onClick={() => move(1)}>
              <AltArrowRightIcon aria-hidden className="rtl:rotate-180" />
            </IconButton>
          </div>
        }
      />
      <MonthCalendar
        members={overview.data.members.map((member) => member.person)}
        range={range}
        today={today}
      />
    </Page>
  );
}

function MonthCalendar({
  members,
  range,
  today,
}: {
  members: { id: string; name: string }[];
  range: { month: string; from: string; to: string };
  today: string;
}) {
  const calendar = useGetTeamLeaveCalendar({ from: range.from, to: range.to });
  if (calendar.isPending) {
    return <Skeleton className="h-60 w-full" />;
  }
  if (calendar.isError) {
    return (
      <Card>
        <ErrorState error={calendar.error} onRetry={() => void calendar.refetch()} />
      </Card>
    );
  }
  const rows = calendarRows(members, calendar.data);
  if (rows.length === 0) {
    return (
      <Card>
        <EmptyState icon={CalendarRangeIcon} title="No one reports to you this month." />
      </Card>
    );
  }
  return (
    <div className="flex flex-col gap-4">
      <CalendarLegend />
      <CalendarGrid
        label={`Team calendar, ${formatMonth(range.month)}`}
        dates={datesBetween(range.from, range.to)}
        rows={rows}
        today={today}
      />
    </div>
  );
}
