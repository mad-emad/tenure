import { type Status, statusStyle } from "@/components/shared/status-tones";
import { formatHours } from "@/lib/format";
import { cn } from "@/lib/utils";
import {
  type CalendarWeek,
  hoursFigure,
  type RingSegment,
  shortHours,
  weekTotal,
} from "../attendance-weeks";
import { hoursColumn, ringTone } from "./month-frame";

// A week's hours, the last cell of its row (UI-58), as one compact unit: a small ring of the
// week's working days, then the figure, "33.3" over "of 40 h". The ring has one arc per working
// day, as long as the shift's day it is read against and in the colour of its status (the colour
// its tile's number is written in), so a week of present days reads green, an absence shows as
// a red arc and the running week shows its days still to come as the quiet track. The unit has
// one width in every row, so down the month the rings stand in one column and the figures start
// on one line. In a narrow card it ends the row's caption, the figure on one line. A week the API
// has not reached shows a quiet dash; a week with nothing to read by (days off only) its hours
// alone. Screen readers hear the whole week as a sentence.
export function WeekHours({
  week,
  reference,
  ring,
}: {
  week: CalendarWeek;
  reference: number | null;
  ring: RingSegment[];
}) {
  const total = weekTotal(week);
  const cell = cn("flex items-center gap-2 whitespace-nowrap tabular-nums", hoursColumn);
  const figure =
    "flex items-baseline gap-1 @lg/month:flex-col @lg/month:items-start @lg/month:gap-0";
  const slot = (
    <span aria-hidden className="hidden size-6 shrink-0 @lg/month:block @2xl/month:size-7" />
  );
  if (total === null) {
    return (
      <span className={cn(cell, "text-muted-foreground")}>
        {slot}
        <span aria-hidden className={figure}>
          –
        </span>
        <span className="sr-only">No days yet in week {week.number}</span>
      </span>
    );
  }
  // A week of days off only: nothing worked and nothing expected, so its "0 h" recedes.
  const quiet = reference === null && week.workedMinutes === 0;
  return (
    <span className={cell}>
      {ring.length === 0 ? slot : <WeekRing segments={ring} />}
      <span aria-hidden className={figure}>
        <span className={cn("@2xl/month:text-sm", quiet ? "text-muted-foreground" : "font-medium")}>
          {reference === null ? total : hoursFigure(week.workedMinutes)}
        </span>
        {reference === null ? null : (
          <span className="text-muted-foreground">of {shortHours(reference)}</span>
        )}
      </span>
      <span className="sr-only">{weekSentence(week, reference, ring)}</span>
    </span>
  );
}

/** "33 h 18 min worked in week 50, of 40 h expected: 4 days present, 1 day absent." */
function weekSentence(week: CalendarWeek, reference: number | null, ring: RingSegment[]): string {
  const counts = new Map<Status | null, number>();
  for (const segment of ring) {
    counts.set(segment.status, (counts.get(segment.status) ?? 0) + 1);
  }
  const parts = [...counts].map(([status, count]) => {
    const days = count === 1 ? "1 day" : `${String(count)} days`;
    return status === null
      ? `${days} to come`
      : `${days} ${statusStyle(status).label.toLowerCase()}`;
  });
  const expected = reference === null ? "" : `, of ${formatHours(reference)} expected`;
  const list = parts.length === 0 ? "" : `: ${parts.join(", ")}`;
  return `${formatHours(week.workedMinutes)} worked in week ${String(week.number)}${expected}${list}.`;
}

// The ring: one arc per working day from twelve o'clock, each as long as its share of the week's
// shift hours, with a small gap between arcs. 16 px in a caption, 24 px in the hours column (28 px
// in a roomy card); the stroke scales with it. Decorative: the sentence beside it says the same.
function WeekRing({ segments }: { segments: RingSegment[] }) {
  const total = segments.reduce((sum, segment) => sum + segment.minutes, 0);
  const gap = segments.length > 1 ? 4 : 0;
  const arcs = segments.map((segment, index) => {
    const start = segments.slice(0, index).reduce((sum, before) => sum + before.minutes, 0);
    return {
      segment,
      offset: (start / total) * 100 + gap / 2,
      length: Math.max((segment.minutes / total) * 100 - gap, 1),
    };
  });
  return (
    <svg
      aria-hidden
      viewBox="0 0 32 32"
      className="size-4 shrink-0 -rotate-90 @lg/month:size-6 @2xl/month:size-7"
      fill="none"
      strokeWidth={4}
    >
      {arcs.map(({ segment, offset, length }) => (
        <circle
          key={segment.date}
          cx={16}
          cy={16}
          r={13}
          pathLength={100}
          strokeDasharray={`${String(length)} 100`}
          strokeDashoffset={-offset}
          className={
            segment.status === null ? "stroke-muted" : ringTone[statusStyle(segment.status).tone]
          }
        />
      ))}
    </svg>
  );
}
