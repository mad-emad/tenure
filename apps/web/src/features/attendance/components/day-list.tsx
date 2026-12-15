"use client";

import type { ReactNode } from "react";
import { IconButton } from "@/components/ui/icon-button";
import { DateText, Duration } from "@/components/shared/format";
import { StatusBadge } from "@/components/shared/status-badge";
import { Card } from "@/components/ui/card";
import type { DayResponse, PunchResponse } from "@/lib/api/generated/model";
import { cn } from "@/lib/utils";
import { dayBadge, halfDayText, punchIntervals, timelineOffset } from "../attendance-display";

type DayAction = {
  label: string;
  icon: ReactNode;
  onSelect: (day: DayResponse) => void;
  /** Whether the day offers the action; every day by default. */
  appliesTo?: (day: DayResponse) => boolean;
};

type DayListProps = {
  days: DayResponse[];
  /** A day's action: "Edit day" when the API's `can.edit` allows it (ATT-40), or a correction. */
  action?: DayAction;
};

function Timeline({ day }: { day: DayResponse }) {
  const offset = (p: PunchResponse) => timelineOffset(day.date, p.localDate, p.localTime);
  return (
    <div aria-hidden className="relative h-2 w-full rounded-full bg-muted">
      {punchIntervals(day.punches).map(({ start, end }) => {
        const from = offset(start);
        const to = end === null ? from : offset(end);
        return (
          <span
            key={start.id}
            className={cn(
              "absolute inset-y-0 rounded-full",
              end === null ? "bg-warning-line" : "bg-primary",
            )}
            style={{ insetInlineStart: `${from}%`, width: `max(${to - from}%, 0.5rem)` }}
          />
        );
      })}
    </div>
  );
}

function PunchTime({ punch }: { punch: PunchResponse | undefined }) {
  return punch === undefined ? (
    <span className="text-muted-foreground">–</span>
  ) : (
    <DateText value={punch.occurredAt} show="time" />
  );
}

function DayLabel({ day }: { day: DayResponse }) {
  const half = halfDayText(day);
  return (
    <div className="flex flex-wrap items-center gap-2">
      <span className="font-medium">
        <DateText value={day.date} />
      </span>
      <StatusBadge status={dayBadge(day)} />
      {half === null ? null : <span className="text-sm text-muted-foreground">{half}</span>}
      {day.holiday === null ? null : (
        <span className="text-sm text-muted-foreground">{day.holiday.name}</span>
      )}
      {day.isCurrentWorkDate ? <span className="text-sm text-muted-foreground">Today</span> : null}
    </div>
  );
}

function Hours({ day }: { day: DayResponse }) {
  if (day.holiday !== null && day.workedMinutes > 0) {
    return <Duration minutes={day.workedMinutes} multiplier={day.holiday.multiplier} />;
  }
  return <Duration minutes={day.workedMinutes} />;
}

// One row per day (UI-58): from `md` up the five columns date, check-in, timeline, check-out and
// hours; below it the same values as labelled lines. Every value comes from the API.
export function DayList({ days, action }: DayListProps) {
  return (
    <Card flush>
      <ol className="divide-y" aria-label="Days">
        <li
          aria-hidden
          className="hidden grid-cols-[minmax(0,2fr)_6rem_minmax(0,2fr)_6rem_7rem_2.5rem] gap-4 px-4 py-2 text-sm text-muted-foreground md:grid"
        >
          <span>Date</span>
          <span>Check-in</span>
          <span>Timeline</span>
          <span>Check-out</span>
          <span className="text-end">Hours</span>
          <span />
        </li>
        {days.map((day) => {
          const checkIn = day.punches.find((p) => p.kind === "checkIn");
          const checkOut = day.punches.findLast((p) => p.kind === "checkOut");
          return (
            <li
              key={day.date}
              className="grid gap-2 px-4 py-3 md:grid-cols-[minmax(0,2fr)_6rem_minmax(0,2fr)_6rem_7rem_2.5rem] md:items-center md:gap-4"
            >
              <DayLabel day={day} />
              <dl className="contents text-sm">
                <div className="flex justify-between gap-2 md:block">
                  <dt className="text-muted-foreground md:sr-only">Check-in</dt>
                  <dd className="tabular-nums">
                    <PunchTime punch={checkIn} />
                  </dd>
                </div>
                <div className="hidden md:block">
                  <Timeline day={day} />
                </div>
                <div className="flex justify-between gap-2 md:block">
                  <dt className="text-muted-foreground md:sr-only">Check-out</dt>
                  <dd className="tabular-nums">
                    <PunchTime punch={checkOut} />
                  </dd>
                </div>
                <div className="flex justify-between gap-2 md:block md:text-end">
                  <dt className="text-muted-foreground md:sr-only">Hours</dt>
                  <dd>
                    <Hours day={day} />
                  </dd>
                </div>
              </dl>
              <div className="flex justify-end">
                {action === undefined || action.appliesTo?.(day) === false ? null : (
                  <IconButton label={action.label} onClick={() => action.onSelect(day)}>
                    {action.icon}
                  </IconButton>
                )}
              </div>
            </li>
          );
        })}
      </ol>
    </Card>
  );
}
