"use client";

import { ChevronLeftIcon, ChevronRightIcon } from "lucide-react";
import { parseAsString, useQueryState } from "nuqs";
import { IconButton } from "@/components/ui/icon-button";
import { useSession } from "@/lib/session/session-provider";
import { monthLabel, monthParamRange, shiftMonth, zoneToday } from "../attendance-display";

/**
 * The month an attendance page shows, kept in `?month=2027-03` so it survives reload and Back.
 * Without the parameter it is today's month in the organization's zone (ATT-61).
 */
export function useAttendanceMonth() {
  const { organization } = useSession();
  const [month, setMonth] = useQueryState("month", parseAsString.withOptions({ history: "push" }));
  const today = zoneToday(organization.timeZone);
  const range = monthParamRange(month, today);
  const currentMonth = today.slice(0, 7);
  return {
    range,
    label: monthLabel(range.from),
    isCurrent: range.from.slice(0, 7) === currentMonth,
    move: (delta: number) => {
      const next = shiftMonth(range.from, delta).slice(0, 7);
      void setMonth(next === currentMonth ? null : next);
    },
  };
}

export type AttendanceMonth = ReturnType<typeof useAttendanceMonth>;

/** Previous and next month around the month's name; there is nothing to show after this month. */
export function MonthSwitcher({ month }: { month: AttendanceMonth }) {
  return (
    <div className="flex items-center gap-1">
      <IconButton label="Previous month" variant="outline" onClick={() => month.move(-1)}>
        <ChevronLeftIcon aria-hidden className="rtl:rotate-180" />
      </IconButton>
      <p aria-live="polite" className="min-w-36 text-center font-medium tabular-nums">
        {month.label}
      </p>
      <IconButton
        label="Next month"
        variant="outline"
        disabled={month.isCurrent}
        onClick={() => month.move(1)}
      >
        <ChevronRightIcon aria-hidden className="rtl:rotate-180" />
      </IconButton>
    </div>
  );
}
