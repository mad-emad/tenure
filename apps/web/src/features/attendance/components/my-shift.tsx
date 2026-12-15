"use client";

import { CalendarIcon } from "@solar-icons/react/linear/calendar";
import { CalendarXIcon } from "@solar-icons/react/linear/calendar-x";
import { ClockCircleIcon } from "@solar-icons/react/linear/clock-circle";
import { type ReactNode, useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import {
  CardSection,
  MoreButton,
  RowList,
  rowClasses,
  SectionCard,
} from "@/components/shared/section-card";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { TagDot } from "@/components/shared/tag-dot";
import { Skeleton } from "@/components/ui/skeleton";
import { useGetMyShift } from "@/lib/api/generated/attendance/attendance";
import type { CurrentShiftResponse, GetMyShiftResponse } from "@/lib/api/generated/model";
import { cn } from "@/lib/utils";
import { shortTime, workingDaysText } from "../attendance-display";

// The rail of My attendance: the shift in force with its history, and the holidays that apply
// to the person (SHF-07, SHF-21, SHF-26, SHF-35). Each is a `SectionCard`, as on the home page.

function useShift() {
  const shift = useGetMyShift();
  const body = (render: (data: GetMyShiftResponse) => ReactNode) => {
    if (shift.isPending) {
      return <Skeleton className="h-20 w-full" />;
    }
    if (shift.isError) {
      return <ErrorState error={shift.error} onRetry={() => void shift.refetch()} />;
    }
    return render(shift.data);
  };
  return body;
}

export function ShiftCard({ current }: { current: CurrentShiftResponse | null }) {
  const body = useShift();
  return (
    <SectionCard title="My shift" icon={ClockCircleIcon}>
      {current === null ? (
        <EmptyState icon={ClockCircleIcon} title="No shift is in force." />
      ) : (
        <div className="flex items-center gap-3 rounded-lg bg-background p-3">
          <span className="flex size-10 shrink-0 items-center justify-center rounded-md bg-card">
            <ClockCircleIcon aria-hidden className="size-5" />
          </span>
          <span className="flex min-w-0 flex-col">
            <span className="flex items-center gap-2 text-sm font-medium">
              <TagDot color={current.color} />
              <span className="truncate">{current.name}</span>
            </span>
            <span className="text-xs text-muted-foreground tabular-nums">
              {shortTime(current.startTime)}–{shortTime(current.endTime)} ·{" "}
              {workingDaysText(current.workingDays)}
            </span>
          </span>
        </div>
      )}
      {body(({ history }) =>
        history.length === 0 ? null : (
          <CardSection label="History">
            <RowList as="ol">
              {history.toReversed().map((p) => (
                <li key={p.id} className={rowClasses}>
                  <span className="flex min-w-0 items-center gap-2">
                    <TagDot color={p.color} />
                    <span className="truncate">{p.shiftName}</span>
                  </span>
                  <span className="shrink-0 text-xs text-muted-foreground">
                    <DateText value={p.startsOn} /> –{" "}
                    {p.endsOn === null ? (
                      p.isCurrent ? (
                        "now"
                      ) : (
                        "ongoing"
                      )
                    ) : (
                      <DateText value={p.endsOn} />
                    )}
                  </span>
                </li>
              ))}
            </RowList>
          </CardSection>
        ),
      )}
    </SectionCard>
  );
}

// Upcoming holidays first; the rest of the year's open on request, so the card stays short.
const upcomingShown = 4;

export function HolidaysCard({ today }: { today: string }) {
  const body = useShift();
  const [all, setAll] = useState(false);
  return (
    <SectionCard title="Holidays" icon={CalendarIcon}>
      {body(({ holidays }) => {
        if (holidays.length === 0) {
          return <EmptyState icon={CalendarXIcon} title="No holidays this year or next." />;
        }
        const upcoming = holidays.filter((h) => h.date >= today);
        const list = all ? holidays : upcoming.slice(0, upcomingShown);
        const more = holidays.length - list.length;
        return (
          <>
            {list.length === 0 ? (
              <p className="text-sm text-muted-foreground">No more holidays this year.</p>
            ) : (
              <RowList>
                {list.map((h) => (
                  <li
                    key={h.date}
                    className={cn(rowClasses, h.date < today && "text-muted-foreground")}
                  >
                    <span className="truncate">{h.name}</span>
                    <span className="shrink-0 text-muted-foreground">
                      <DateText value={h.date} />
                    </span>
                  </li>
                ))}
              </RowList>
            )}
            {more > 0 || all ? (
              <MoreButton aria-expanded={all} onClick={() => setAll(!all)}>
                {all ? "Show upcoming only" : `Show all ${String(holidays.length)}`}
              </MoreButton>
            ) : null}
          </>
        );
      })}
    </SectionCard>
  );
}
