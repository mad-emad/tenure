"use client";

import { DateText } from "@/components/shared/format";
import { statusStyle } from "@/components/shared/status-tones";
import type { DayResponse } from "@/lib/api/generated/model";
import { formatHours } from "@/lib/format";
import { cn } from "@/lib/utils";
import { dayBadge } from "../attendance-display";
import { type CalendarWeek, type RingSegment, shortHours } from "../attendance-weeks";
import { dayColumns, tileTone, tileWord, weekColumn } from "./month-frame";
import { WeekHours } from "./week-hours";

// One week of the month as a row: its number at the start, seven square days, and its hours at
// the end, beside the ring of its working days. Rows are 8 px apart, the gutter between two days.
// In a narrow card the number and the hours fold into a header line above the days, 8 px over
// them, and a hairline 12 px below the days and 12 px above the next header parts the weeks, so
// each reads header then days. The week
// that holds today has its number in a filled circle, so the eye finds this week first.
export function WeekRow({
  week,
  byDate,
  reference,
  ring,
  onOpenDay,
}: {
  week: CalendarWeek;
  byDate: ReadonlyMap<string, DayResponse>;
  /** The shift's minutes for the row's reached days, or null when there is nothing to read by. */
  reference: number | null;
  ring: RingSegment[];
  onOpenDay: (day: DayResponse) => void;
}) {
  const current = week.dates.some(
    (date) => date !== null && byDate.get(date)?.isCurrentWorkDate === true,
  );
  return (
    <li
      aria-label={`Week ${String(week.number)}`}
      className="flex flex-col gap-2 py-3 first:pt-0 last:pb-0 @lg/month:flex-row @lg/month:items-center @lg/month:py-0"
    >
      <div className="flex items-center justify-between gap-2 text-xs @lg/month:contents">
        <span
          aria-hidden
          className={cn("flex items-center gap-1 tabular-nums @lg/month:order-1", weekColumn)}
        >
          <span className="text-muted-foreground @lg/month:hidden">Week</span>
          <span
            className={cn(
              "flex h-6 shrink-0 items-center justify-center rounded-full @lg/month:size-7",
              current ? "w-6 bg-foreground font-medium text-background" : "text-muted-foreground",
            )}
          >
            {week.number}
          </span>
        </span>
        <span className="flex @lg/month:order-3">
          <WeekHours week={week} reference={reference} ring={ring} />
        </span>
      </div>
      <div className={cn(dayColumns, "@lg/month:order-2")}>
        {week.dates.map((date, index) => {
          if (date === null) {
            return <span key={`blank-${String(index)}`} aria-hidden />;
          }
          const day = byDate.get(date);
          return day === undefined ? (
            <FutureTile key={date} date={date} />
          ) : (
            <DayTile key={date} day={day} onOpen={() => onOpenDay(day)} />
          );
        })}
      </div>
    </li>
  );
}

// Every day is the same square. In a narrow card the number and, under it, the hours or the
// status's short word are centred; from a roomy one the number sits at the top and the hours or
// the status's word at the bottom of the start edge, like a cell of a table. The pseudo-element
// keeps the tap area at 40 px on the narrowest phone.
const tileShape =
  "relative flex aspect-square min-w-0 flex-col items-center justify-center gap-1 rounded-md leading-none tabular-nums after:absolute after:-inset-px @2xl/month:items-start @2xl/month:text-start @2xl/month:justify-between @2xl/month:p-2";

function DayTile({ day, onOpen }: { day: DayResponse; onOpen: () => void }) {
  const { label, tone } = statusStyle(dayBadge(day));
  return (
    <button
      type="button"
      aria-haspopup="dialog"
      onClick={onOpen}
      className={cn(
        tileShape,
        tileTone[tone],
        "outline-ring transition-shadow duration-150 ease-out hover:ring-1 hover:ring-current/40 hover:ring-inset focus-visible:outline-2 focus-visible:outline-offset-2",
        day.isCurrentWorkDate && "ring-1 ring-foreground ring-inset hover:ring-foreground",
      )}
    >
      <span aria-hidden className="text-sm leading-none font-medium">
        {Number(day.date.slice(8, 10))}
      </span>
      <span className="sr-only">
        <DateText value={day.date} />, {label}
        {day.workedMinutes > 0 ? `, ${formatHours(day.workedMinutes)}` : null}
        {day.isCurrentWorkDate ? ", today" : null}
      </span>
      <TileFoot day={day} />
    </button>
  );
}

// The foot of a tile: the hours worked, or on a day with none the word for its status, short in
// a narrow card and in full in a roomy one, always on one line.
function TileFoot({ day }: { day: DayResponse }) {
  if (day.workedMinutes > 0) {
    return (
      <span aria-hidden className="text-xs leading-none">
        {shortHours(day.workedMinutes)}
      </span>
    );
  }
  const word = tileWord[dayBadge(day)];
  return word === undefined ? null : (
    <span aria-hidden className="text-xs leading-none whitespace-nowrap">
      <span className="@2xl/month:hidden">{word.short}</span>
      <span className="hidden @2xl/month:inline">{word.full}</span>
    </span>
  );
}

// A day the API has not reached (after today): the tile's square drawn as a dashed hairline with
// its number where a tile writes it, so it reads as a day of the month that is not open yet. It is
// not a control and takes no focus; screen readers read its date as still to come.
function FutureTile({ date }: { date: string }) {
  return (
    <span
      className={cn(
        tileShape,
        "text-muted-foreground outline-1 -outline-offset-1 outline-border outline-dashed",
      )}
    >
      <span aria-hidden className="text-sm leading-none">
        {Number(date.slice(8, 10))}
      </span>
      <span className="sr-only">
        <DateText value={date} />, still to come
      </span>
    </span>
  );
}
