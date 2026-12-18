import { Avatar } from "@/components/shared/avatar";
import { formatHours } from "@/lib/format";
import { cn } from "@/lib/utils";
import { longDate } from "../../dashboard-display";
import type { Occasion } from "../../home-model";
import type { WeekDay, WeekDayKind } from "../../home-week";

// The week as seven columns, Monday to Sunday: each day a bar of the hours worked against a
// full day, so the week's shape shows before a single number is read.

const tracks: Record<WeekDayKind, string> = {
  worked: "bg-muted",
  partial: "bg-muted",
  open: "bg-muted",
  ahead: "bg-muted",
  missed: "bg-danger-subtle",
  leave: "bg-tag-violet/25",
  holiday: "bg-tag-blue/20",
  off: "border border-dashed",
};

const fills: Partial<Record<WeekDayKind, string>> = {
  worked: "bg-tag-emerald",
  partial: "bg-tag-amber",
  leave: "bg-tag-violet",
};

const words: Partial<Record<WeekDayKind, string>> = {
  missed: "Absent",
  leave: "Leave",
  holiday: "Holiday",
  off: "Off",
};

export function WeekRibbon({ days, marks }: { days: WeekDay[]; marks: Occasion[] }) {
  return (
    <ol aria-label="This week" className="grid grid-cols-7 gap-1.5 sm:gap-3">
      {days.map((day) => (
        <DayColumn
          key={day.date}
          day={day}
          people={marks.filter((mark) => mark.date === day.date && mark.person !== null)}
        />
      ))}
    </ol>
  );
}

function DayColumn({ day, people }: { day: WeekDay; people: Occasion[] }) {
  const today = day.when === "today";
  const worked = day.minutes > 0 ? `, ${formatHours(day.minutes)}` : "";
  return (
    <li className="flex min-w-0 flex-col items-center gap-2">
      <span className="sr-only">
        {longDate(day.date)}: {day.label}
        {worked}
      </span>
      <span aria-hidden className={cn("text-xs", today ? "font-medium" : "text-muted-foreground")}>
        {day.weekday}
      </span>
      <span
        aria-hidden
        className={cn(
          "flex size-8 items-center justify-center rounded-full text-sm font-medium tabular-nums",
          today && "bg-foreground text-background",
          day.when === "future" && "text-muted-foreground",
        )}
      >
        {day.dayNumber}
      </span>
      <span
        aria-hidden
        className={cn(
          "flex h-28 w-full max-w-16 items-end overflow-hidden rounded-lg md:h-36",
          tracks[day.kind],
        )}
      >
        <span
          className={cn(
            "w-full rounded-lg transition-[height] duration-500 ease-out",
            today ? "bg-foreground" : fills[day.kind],
          )}
          style={{ height: `${String(Math.round(day.fill * 100))}%` }}
        />
      </span>
      <span
        aria-hidden
        className="min-h-8 text-center text-[0.6875rem] leading-tight whitespace-pre-line text-muted-foreground tabular-nums"
      >
        {day.minutes > 0 ? formatHours(day.minutes).replace(" h ", " h\n") : words[day.kind]}
      </span>
      {people.length === 0 ? null : (
        <span className="flex ps-1.5">
          {people.slice(0, 2).map((mark) => (
            <Avatar
              key={mark.key}
              name={mark.title}
              pictureUrl={mark.person?.pictureUrl ?? null}
              size={24}
              className="-ms-1.5 ring-2 ring-card"
            />
          ))}
        </span>
      )}
    </li>
  );
}
