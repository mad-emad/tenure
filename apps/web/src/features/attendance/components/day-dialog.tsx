"use client";

import { CalendarXIcon } from "@solar-icons/react/linear/calendar-x";
import { PenNewSquareIcon } from "@solar-icons/react/linear/pen-new-square";
import { DetailList } from "@/components/shared/detail-list";
import { EmptyState } from "@/components/shared/empty-state";
import { DateText } from "@/components/shared/format";
import { CardSection } from "@/components/shared/section-card";
import { StatusBadge } from "@/components/shared/status-badge";
import { statusStyle } from "@/components/shared/status-tones";
import { Button } from "@/components/ui/button";
import { ResponsiveDialog } from "@/components/ui/responsive-dialog";
import type { CurrentShiftResponse, DayResponse } from "@/lib/api/generated/model";
import { dayBadge, halfDayText, weekdayName } from "../attendance-display";
import { useReturnFocus } from "../hooks/use-return-focus";
import { DayHours, useDayTrack } from "./day-hours";
import { Sessions } from "./sessions";

// One day of My attendance, opened from its tile (UI-58): the date as the title with the status
// under it; the worked time read against the shift's day, over the day drawn on a time track (the
// shift's hours as a band, the sessions as bars on it) and its key; the sessions in words; the
// half-day and holiday notes; then "Request correction", which a full-day leave day never offers
// (ATT-51). A day with neither a shift window nor a punch says so in place of the track. Closing
// gives the focus back to the tile.
export function DayDialog({
  day,
  shift,
  onClose,
  onCorrect,
}: {
  day: DayResponse;
  shift: CurrentShiftResponse | null;
  onClose: () => void;
  onCorrect: (day: DayResponse) => void;
}) {
  const badge = dayBadge(day);
  const track = useDayTrack(day, shift);
  useReturnFocus();
  return (
    <ResponsiveDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={
        <>
          {weekdayName(day.date)}, <DateText value={day.date} />
        </>
      }
      description={
        <span className="flex flex-wrap items-center gap-2">
          <StatusBadge status={badge} />
          {day.isCurrentWorkDate ? <span>Today, still in progress</span> : null}
        </span>
      }
      footer={
        day.status === "leave" ? undefined : (
          <>
            <p className="hidden text-sm text-muted-foreground sm:me-auto sm:block">
              Something missing or wrong?
            </p>
            <Button variant="outline" onClick={() => onCorrect(day)}>
              <PenNewSquareIcon aria-hidden />
              Request correction
            </Button>
          </>
        )
      }
    >
      {track === null ? (
        <div className="rounded-lg bg-card">
          <EmptyState icon={CalendarXIcon} title="No check-in on this day." />
        </div>
      ) : (
        <>
          <DayHours day={day} shift={shift} track={track} tone={statusStyle(badge).tone} />
          <CardSection label="Sessions">
            {day.punches.length === 0 ? (
              <p className="rounded-lg bg-card px-4 py-3 text-sm text-muted-foreground">
                No check-in on this day.
              </p>
            ) : (
              <Sessions
                punches={day.punches}
                label="Sessions"
                live={day.isCurrentWorkDate}
                on="dialog"
              />
            )}
          </CardSection>
        </>
      )}
      <DayNotes day={day} />
    </ResponsiveDialog>
  );
}

function DayNotes({ day }: { day: DayResponse }) {
  const half = halfDayText(day);
  const notes = [
    ...(half === null ? [] : [{ label: "Half-day leave", value: half }]),
    ...(day.holiday === null
      ? []
      : [
          {
            label: "Holiday",
            value: `${day.holiday.name}, worked hours count × ${String(day.holiday.multiplier)}`,
          },
        ]),
  ];
  return notes.length === 0 ? null : <DetailList rows={notes} />;
}
