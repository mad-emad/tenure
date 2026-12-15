"use client";

import { AltArrowLeftIcon } from "@solar-icons/react/linear/alt-arrow-left";
import { AltArrowRightIcon } from "@solar-icons/react/linear/alt-arrow-right";
import type { ComponentProps } from "react";
import { DayPicker, type MonthCaptionProps, useDayPicker } from "react-day-picker";
import { cn } from "@/lib/utils";
import { buttonVariants } from "./button";
import { IconButton } from "./icon-button";
import { OptionSelect } from "./select";

// The one file that imports the date picker (06-tooling.md TOOL-14, 10-interface.md UI-75).
// Weeks start on Monday; the grid is navigable with the arrow keys and announces the focused
// date (A11Y-19). Its head is the month and the year as two quiet selects, so a far date is two
// choices away, with the previous and next month at its end. Days are 40 px squares, `rounded-md`
// inside the popover's 4 px inset (UI-13): the chosen day is filled, today is ringed.

const monthNames = Array.from({ length: 12 }, (_, month) =>
  new Intl.DateTimeFormat("en", { month: "long", timeZone: "UTC" }).format(
    new Date(Date.UTC(2026, month, 1)),
  ),
);

const monthOptions = monthNames.map((label, month) => ({ value: String(month), label }));

function yearOptions(start: Date | undefined, end: Date | undefined, shown: number) {
  const thisYear = new Date().getFullYear();
  const first = start?.getFullYear() ?? Math.min(shown, thisYear - 100);
  const last = end?.getFullYear() ?? Math.max(shown, thisYear + 10);
  return Array.from({ length: last - first + 1 }, (_, index) => {
    const year = String(first + index);
    return { value: year, label: year };
  });
}

function MonthCaption({ calendarMonth, displayIndex, className }: MonthCaptionProps) {
  const { goToMonth, previousMonth, nextMonth, months, dayPickerProps } = useDayPicker();
  const shown = calendarMonth.date;
  const year = shown.getFullYear();
  const first = displayIndex === 0;
  const last = displayIndex === months.length - 1;
  // A later month of a two-month range follows the first, so only the first is chosen.
  const offset = (target: Date) => new Date(target.getFullYear(), target.getMonth() - displayIndex);
  return (
    <div className={cn("flex h-10 items-center justify-between gap-1", className)}>
      {first ? (
        <div className="flex items-center">
          <OptionSelect
            quiet
            aria-label="Month"
            options={monthOptions}
            value={String(shown.getMonth())}
            onValueChange={(month) => goToMonth(new Date(year, Number(month)))}
          />
          <OptionSelect
            quiet
            aria-label="Year"
            options={yearOptions(dayPickerProps.startMonth, dayPickerProps.endMonth, year)}
            value={String(year)}
            onValueChange={(next) => goToMonth(new Date(Number(next), shown.getMonth()))}
          />
        </div>
      ) : (
        <span className="px-2 text-sm font-medium">
          {monthNames[shown.getMonth()]} {year}
        </span>
      )}
      {last ? (
        <div className="flex items-center">
          <IconButton
            label="Previous month"
            tooltip={false}
            variant="ghost"
            disabled={previousMonth === undefined}
            onClick={() => previousMonth && goToMonth(offset(previousMonth))}
          >
            <AltArrowLeftIcon aria-hidden className="rtl:rotate-180" />
          </IconButton>
          <IconButton
            label="Next month"
            tooltip={false}
            variant="ghost"
            disabled={nextMonth === undefined}
            onClick={() => nextMonth && goToMonth(offset(nextMonth))}
          >
            <AltArrowRightIcon aria-hidden className="rtl:rotate-180" />
          </IconButton>
        </div>
      ) : null}
    </div>
  );
}

export function Calendar({ className, classNames, ...props }: ComponentProps<typeof DayPicker>) {
  return (
    <DayPicker
      weekStartsOn={1}
      showOutsideDays
      hideNavigation
      className={cn("w-fit p-2", className)}
      classNames={{
        months: "flex flex-col gap-4 md:flex-row",
        month: "flex flex-col gap-2",
        month_caption: "",
        month_grid: "border-collapse",
        weekdays: "flex",
        weekday: "w-10 text-xs font-normal text-muted-foreground",
        week: "mt-0.5 flex",
        day: "relative size-10 p-0 text-center text-sm tabular-nums",
        day_button: cn(buttonVariants({ variant: "ghost" }), "size-10 p-0 font-normal"),
        selected:
          "[&>button]:bg-primary [&>button]:font-medium [&>button]:text-primary-foreground [&>button]:hover:bg-primary",
        range_middle: "[&>button]:bg-accent! [&>button]:text-accent-foreground!",
        today:
          "[&>button]:font-semibold [&>button]:ring-1 [&>button]:ring-foreground [&>button]:ring-inset",
        outside: "text-muted-foreground",
        disabled: "[&>button]:cursor-not-allowed [&>button]:opacity-50",
        hidden: "invisible",
        ...classNames,
      }}
      components={{ MonthCaption }}
      {...props}
    />
  );
}
