import type { StatusTone } from "@/components/shared/status-tones";
import { formatTime } from "@/lib/format";
import { cn } from "@/lib/utils";
import { clockTime, type DayTrack, type TrackSegment } from "../time-track";
import { markTone } from "./month-frame";

// A day drawn on a line of time: the shift's hours as a quiet band, each session as a bar in the
// day's tone lying on it, and the hours named underneath. A check-in that never got its check-out
// is a single point. The drawing is decorative: the sessions list under it says the same in words.

/** "9 AM" for a whole hour of the track, from the one time format (UI-34). */
function hourLabel(minute: number): string {
  return formatTime(clockTime(minute), "UTC").replace(":00", "");
}

export function DayTrackLine({ track, tone }: { track: DayTrack; tone: StatusTone }) {
  const span = track.to - track.from;
  const at = (minute: number) => `${String(((minute - track.from) / span) * 100)}%`;
  const width = (from: number, to: number) => `${String(((to - from) / span) * 100)}%`;
  return (
    <div aria-hidden className="flex flex-col gap-2">
      <div className="relative h-10">
        <span className="absolute inset-x-0 top-1/2 h-px bg-border" />
        {track.band === null ? null : <Band track={track} band={track.band} />}
        {track.segments.map((segment) => (
          <Segment key={segment.key} segment={segment} tone={tone} at={at} width={width} />
        ))}
      </div>
      <div className="relative h-4 text-xs text-muted-foreground tabular-nums">
        {track.ticks.map((tick) => (
          <span
            key={tick}
            className="absolute -translate-x-1/2 whitespace-nowrap rtl:translate-x-1/2"
            style={{ insetInlineStart: at(tick) }}
          >
            {hourLabel(tick)}
          </span>
        ))}
      </div>
    </div>
  );
}

// The shift's hours: a quiet band, ruled faintly at the hours the track names.
function Band({ track, band }: { track: DayTrack; band: { from: number; to: number } }) {
  const span = track.to - track.from;
  const length = band.to - band.from;
  return (
    <span
      className="absolute inset-y-0 overflow-hidden rounded-md bg-muted"
      style={{
        insetInlineStart: `${String(((band.from - track.from) / span) * 100)}%`,
        width: `${String((length / span) * 100)}%`,
      }}
    >
      {track.ticks
        .filter((tick) => tick > band.from && tick < band.to)
        .map((tick) => (
          <span
            key={tick}
            className="absolute inset-y-0 w-px bg-border"
            style={{ insetInlineStart: `${String(((tick - band.from) / length) * 100)}%` }}
          />
        ))}
    </span>
  );
}

function Segment({
  segment,
  tone,
  at,
  width,
}: {
  segment: TrackSegment;
  tone: StatusTone;
  at: (minute: number) => string;
  width: (from: number, to: number) => string;
}) {
  if (segment.to === null) {
    return (
      <span
        className={cn("absolute inset-y-3 w-4 rounded-full", markTone[tone])}
        style={{ insetInlineStart: at(segment.from) }}
      />
    );
  }
  return (
    <span
      className={cn("absolute inset-y-3 min-w-2 rounded-full", markTone[tone])}
      style={{ insetInlineStart: at(segment.from), width: width(segment.from, segment.to) }}
    />
  );
}
