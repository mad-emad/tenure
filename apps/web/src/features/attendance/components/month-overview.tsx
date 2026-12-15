"use client";

import { SectionCard } from "@/components/shared/section-card";
import type {
  AttendanceSummary,
  CurrentShiftResponse,
  DayResponse,
} from "@/lib/api/generated/model";
import { cn } from "@/lib/utils";
import { monthWeeks, weekReference, weekRing } from "../attendance-weeks";
import { MonthFigures } from "./month-figures";
import { dayColumns, hoursColumn, weekColumn } from "./month-frame";
import { type AttendanceMonth, MonthSelects, MonthSwitcher } from "./month-switcher";
import { WeekRow } from "./week-row";

// The month on My attendance as one table (ATT-30 to ATT-32, ATT-61, UI-58). The title is the
// month and the year as two quiet selects, with the previous and next month at its end. Under it
// sit the month's figures, then the weekday header, one row per week (its number, seven square
// days, its hours beside a ring of its working days). Each tile names its own status, so the card
// needs no legend. Every past day opens in a dialog. The API decides every status and every
// figure; this only lays them out.

const weekdays = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"] as const;

export function MonthOverview({
  month,
  summary,
  days,
  shift,
  onOpenDay,
}: {
  month: AttendanceMonth;
  summary: AttendanceSummary;
  days: DayResponse[];
  /** The shift in force, whose days each week's hours are read against. */
  shift: CurrentShiftResponse | null;
  onOpenDay: (day: DayResponse) => void;
}) {
  const byDate = new Map(days.map((day) => [day.date, day]));
  const weeks = monthWeeks(month.range.from, month.range.to, days);
  const today = days.find((day) => day.isCurrentWorkDate);
  return (
    <SectionCard
      title={<MonthSelects month={month} />}
      action={
        <>
          <span aria-live="polite" className="sr-only">
            {month.label}
          </span>
          <MonthSwitcher month={month} label={false} />
        </>
      }
      className="@container/month"
    >
      <MonthFigures summary={summary} />
      <div className="flex flex-col gap-2 @lg/month:gap-1">
        <WeekdayHeader today={today?.date} />
        <ol
          aria-label="Weeks of the month"
          className="flex flex-col divide-y divide-border @lg/month:gap-2 @lg/month:divide-y-0"
        >
          {weeks.map((week) => (
            <WeekRow
              key={week.number}
              week={week}
              byDate={byDate}
              reference={weekReference(week, byDate, shift)}
              ring={weekRing(week, byDate, shift)}
              onOpenDay={onOpenDay}
            />
          ))}
        </ol>
      </div>
      {days.length === 0 ? (
        <p className="text-sm text-muted-foreground">No days recorded in this month yet.</p>
      ) : null}
    </SectionCard>
  );
}

// The table's header: the names of its columns. Today's weekday is written darker, so with this
// week's circled number it points at today's tile. Screen readers read each tile's full date instead.
function WeekdayHeader({ today }: { today: string | undefined }) {
  const todayColumn =
    today === undefined ? -1 : (new Date(`${today}T00:00:00Z`).getUTCDay() + 6) % 7;
  return (
    <div aria-hidden className="flex items-center gap-2 text-xs text-muted-foreground">
      <span className={cn("hidden text-center @lg/month:block", weekColumn)}>Wk</span>
      <div className={dayColumns}>
        {weekdays.map((name, index) => (
          <span
            key={name}
            className={cn(
              "text-center @2xl/month:ps-2 @2xl/month:text-start",
              index === todayColumn && "font-medium text-foreground",
            )}
          >
            {name}
          </span>
        ))}
      </div>
      <span className={cn("hidden @lg/month:block", hoursColumn)}>Hours</span>
    </div>
  );
}
