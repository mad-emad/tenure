"use client";

import { Duration } from "@/components/shared/format";
import type { StatusTone } from "@/components/shared/status-tones";
import type { CurrentShiftResponse, DayResponse } from "@/lib/api/generated/model";
import { formatHours, formatTime } from "@/lib/format";
import { useSession } from "@/lib/session/session-provider";
import { cn } from "@/lib/utils";
import { dayReference } from "../attendance-display";
import { type DayTrack, dayTrack, zoneNowMinute } from "../time-track";
import { DayTrackLine } from "./day-track";
import { markTone } from "./month-frame";

/** The day's time track, or null on a day with neither a shift window nor a punch. */
export function useDayTrack(day: DayResponse, shift: CurrentShiftResponse | null): DayTrack | null {
  const { organization } = useSession();
  const now = day.isCurrentWorkDate ? zoneNowMinute(organization.timeZone, day.date) : null;
  return dayTrack(day, shift, now);
}

// The day's hours on one panel: the worked time as the one figure, read against the shift's day
// (with the holiday multiplier, ATT-32), then the day on its time track and the key to it. The
// key's swatches are dots, like the legend's, in the colours of the band and of the sessions.
export function DayHours({
  day,
  shift,
  track,
  tone,
}: {
  day: DayResponse;
  shift: CurrentShiftResponse | null;
  track: DayTrack;
  tone: StatusTone;
}) {
  const reference = dayReference(day, shift);
  return (
    <div className="flex flex-col gap-4 rounded-lg bg-card p-4">
      <div className="flex flex-wrap items-end justify-between gap-x-4 gap-y-1">
        <p className="flex flex-col gap-1">
          <span className="text-xs/5 text-muted-foreground">Worked</span>
          <span className="text-2xl font-semibold">
            {day.holiday === null ? (
              <Duration minutes={day.workedMinutes} />
            ) : (
              <Duration minutes={day.workedMinutes} multiplier={day.holiday.multiplier} />
            )}
          </span>
        </p>
        {reference === null ? null : (
          <p className="pb-1 text-sm text-muted-foreground tabular-nums">
            of {formatHours(reference.minutes)}, {reference.text}
          </p>
        )}
      </div>
      <DayTrackLine track={track} tone={tone} />
      <ul className="flex flex-wrap gap-x-4 gap-y-1 text-xs text-muted-foreground tabular-nums">
        {track.band === null || shift === null ? null : (
          <li className="flex items-center gap-2">
            <span
              aria-hidden
              className="size-2 shrink-0 rounded-full bg-muted ring-1 ring-border ring-inset"
            />
            Shift, {formatTime(shift.startTime, "UTC")} – {formatTime(shift.endTime, "UTC")}
          </li>
        )}
        {track.segments.length === 0 ? null : (
          <li className="flex items-center gap-2">
            <span aria-hidden className={cn("size-2 shrink-0 rounded-full", markTone[tone])} />
            Checked in
          </li>
        )}
      </ul>
    </div>
  );
}
