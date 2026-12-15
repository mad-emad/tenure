"use client";

import { AltArrowLeftIcon } from "@solar-icons/react/linear/alt-arrow-left";
import { AltArrowRightIcon } from "@solar-icons/react/linear/alt-arrow-right";
import { parseAsString, useQueryState } from "nuqs";
import { IconButton } from "@/components/ui/icon-button";
import { OptionSelect } from "@/components/ui/select";
import { useSession } from "@/lib/session/session-provider";
import {
  chosenMonth,
  monthChoices,
  monthLabel,
  monthParamRange,
  shiftMonth,
  zoneToday,
} from "../attendance-display";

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
  const show = (next: string) => void setMonth(next === currentMonth ? null : next);
  return {
    range,
    label: monthLabel(range.from),
    /** This month, `YYYY-MM`: nothing after it can be shown. */
    currentMonth,
    isCurrent: range.from.slice(0, 7) === currentMonth,
    move: (delta: number) => show(shiftMonth(range.from, delta).slice(0, 7)),
    /** Shows the chosen year and month (`"2026"`, `"03"`), never one after this month. */
    choose: (year: string, monthNumber: string) =>
      show(chosenMonth(year, monthNumber, currentMonth)),
  };
}

export type AttendanceMonth = ReturnType<typeof useAttendanceMonth>;

/**
 * Previous and next month around the month's name; there is nothing to show after this month.
 * `label={false}` leaves the name out where a heading beside the arrows already says it.
 */
export function MonthSwitcher({
  month,
  label = true,
}: {
  month: AttendanceMonth;
  label?: boolean;
}) {
  return (
    <div className="flex items-center gap-1">
      <IconButton label="Previous month" variant="outline" onClick={() => month.move(-1)}>
        <AltArrowLeftIcon aria-hidden className="rtl:rotate-180" />
      </IconButton>
      {label ? (
        <p aria-live="polite" className="min-w-36 text-center font-medium tabular-nums">
          {month.label}
        </p>
      ) : null}
      <IconButton
        label="Next month"
        variant="outline"
        disabled={month.isCurrent}
        onClick={() => month.move(1)}
      >
        <AltArrowRightIcon aria-hidden className="rtl:rotate-180" />
      </IconButton>
    </div>
  );
}

/**
 * The month and the year as two quiet selects, as in the date picker's head (UI-75), for a card
 * whose title is the month: a far month is two choices away. The months stop at this one.
 */
export function MonthSelects({ month }: { month: AttendanceMonth }) {
  const shown = month.range.from;
  const { years, months } = monthChoices(shown, month.currentMonth);
  const year = shown.slice(0, 4);
  return (
    <span className="-ms-2 flex items-center">
      <OptionSelect
        quiet
        aria-label="Month"
        className="text-base font-semibold"
        options={months}
        value={shown.slice(5, 7)}
        onValueChange={(next) => month.choose(year, next)}
      />
      {/* Not drawn in a flex row; it keeps the heading's name "December 2026". */}{" "}
      <OptionSelect
        quiet
        aria-label="Year"
        className="text-base font-semibold"
        options={years}
        value={year}
        onValueChange={(next) => month.choose(next, shown.slice(5, 7))}
      />
    </span>
  );
}
