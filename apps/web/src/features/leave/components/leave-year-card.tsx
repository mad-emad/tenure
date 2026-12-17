"use client";

import { AltArrowLeftIcon } from "@solar-icons/react/linear/alt-arrow-left";
import { AltArrowRightIcon } from "@solar-icons/react/linear/alt-arrow-right";
import { type ReactNode, useState } from "react";
import { SectionCard } from "@/components/shared/section-card";
import { TagDot, tagBackgrounds, tagOutlines } from "@/components/shared/tag-dot";
import { IconButton } from "@/components/ui/icon-button";
import { useGetMyShift } from "@/lib/api/generated/attendance/attendance";
import type { RequestListItem } from "@/lib/api/generated/model";
import { formatDateRange } from "@/lib/format";
import { cn } from "@/lib/utils";
import { requestsOfYear, type YearDay, type YearMonth, yearMonths } from "../leave-year";

// The marks of a day without leave. Each state has its own shape as well as its own tone, so
// none is told by colour alone: today is a filled dot inside a halo, a holiday an amber ring, a
// work day a plain dot (darker once it has passed) and a day off a faint speck.
const todayMark = "size-2 bg-foreground ring-2 ring-foreground/25 @2xl/year:size-2.5";
const holidayMark = "size-2.5 border-2 border-tag-amber @2xl/year:size-3";
function dotClasses(day: YearDay): string {
  if (day.today) {
    return todayMark;
  }
  if (day.holiday !== null) {
    return holidayMark;
  }
  if (!day.working) {
    return "size-1 bg-foreground/15 @2xl/year:size-1.5";
  }
  return cn("size-1.5 @2xl/year:size-2", day.past ? "bg-foreground/60" : "bg-foreground/25");
}

/** A run's part in one day: a lone pill, a rounded start or end, or a plain middle. */
function runShape(starts: boolean, ends: boolean): string {
  if (starts && ends) {
    return "mx-auto w-3/5 rounded-full";
  }
  if (starts) {
    return "ms-auto w-4/5 rounded-s-full";
  }
  return ends ? "w-4/5 rounded-e-full" : "w-full";
}

// One day: a dot, or a part of a request's run, which reads as one capsule along the week:
// filled with the policy's colour once approved, outlined in it while it waits. `highlighted` is
// the request pointed at in the list; the others step back.
function Day({ day, highlighted }: { day: YearDay; highlighted: string | null }) {
  if (day.leave === null) {
    return (
      <span className="flex aspect-square items-center justify-center">
        <span className={cn("rounded-full", dotClasses(day))} />
      </span>
    );
  }
  const { request, starts, ends } = day.leave;
  return (
    <span className="flex aspect-square items-center">
      <span
        className={cn(
          "h-3/5 transition-opacity duration-150 ease-out",
          runShape(starts, ends),
          request.status === "waiting"
            ? cn(
                "border-y",
                starts && "border-s",
                ends && "border-e",
                tagOutlines[request.policy.color],
              )
            : tagBackgrounds[request.policy.color],
          highlighted !== null && highlighted !== request.id && "opacity-15",
        )}
      />
    </span>
  );
}

function Month({ month, highlighted }: { month: YearMonth; highlighted: string | null }) {
  const current = month.days.some((day) => day.today);
  return (
    <div className="flex min-w-0 flex-col gap-2">
      <p className={cn("text-xs", current ? "font-semibold" : "text-muted-foreground")}>
        {month.name}
      </p>
      <div className="grid grid-cols-7 gap-y-1">
        {month.days.map((day, index) => (
          <div
            key={day.date}
            style={index === 0 ? { gridColumnStart: month.offset + 1 } : undefined}
          >
            <Day day={day} highlighted={highlighted} />
          </div>
        ))}
      </div>
    </div>
  );
}

function LegendItem({ mark, children }: { mark: ReactNode; children: ReactNode }) {
  return (
    <li className="flex items-center gap-2">
      {mark}
      {children}
    </li>
  );
}

/** "Annual leave, Aug 3 – 14, 2026, approved": the sentence a screen reader hears for a run. */
function runText(request: RequestListItem): string {
  return `${request.policy.name}, ${formatDateRange(request.startDate, request.endDate, "UTC")}, ${request.status}`;
}

// The names of what the year shows, and of nothing it does not.
function Legend({ live, months }: { live: RequestListItem[]; months: YearMonth[] }) {
  const policies = [...new Map(live.map((item) => [item.policy.id, item.policy])).values()];
  const days = months.flatMap((month) => month.days);
  return (
    <ul
      aria-hidden
      className="flex flex-wrap gap-x-4 gap-y-2 border-t pt-4 text-xs text-muted-foreground"
    >
      {policies.map((policy) => (
        <LegendItem key={policy.id} mark={<TagDot color={policy.color} />}>
          {policy.name}
        </LegendItem>
      ))}
      {live.some((request) => request.status === "waiting") ? (
        <LegendItem
          mark={
            <span className="h-2 w-3.5 rounded-full border border-foreground/60 bg-foreground/15" />
          }
        >
          Outlined while waiting
        </LegendItem>
      ) : null}
      {days.some((day) => day.holiday !== null) ? (
        <LegendItem mark={<span className="size-2.5 rounded-full border-2 border-tag-amber" />}>
          Holiday
        </LegendItem>
      ) : null}
      {days.some((day) => day.today) ? (
        <LegendItem
          mark={
            <span className="mx-0.5 size-2 rounded-full bg-foreground ring-2 ring-foreground/25" />
          }
        >
          Today
        </LegendItem>
      ) : null}
    </ul>
  );
}

// The year at a glance (UI-77): twelve small months whose days are dots, with the person's
// approved and waiting leave drawn over them in the policy's colour. It looks one year ahead, as
// far as leave can be requested (LEAVE-51), and back to the first request.
export function LeaveYearCard({
  today,
  requests,
  highlighted,
}: {
  today: string;
  requests: RequestListItem[];
  highlighted: string | null;
}) {
  const shift = useGetMyShift();
  const thisYear = Number(today.slice(0, 4));
  const [year, setYear] = useState(thisYear);
  const firstYear = Math.min(thisYear, ...requests.map((r) => Number(r.startDate.slice(0, 4))));
  const live = requestsOfYear(requests, year);
  const months = yearMonths({
    year,
    today,
    requests,
    holidays: shift.data?.holidays ?? [],
    workingDays: shift.data?.current?.workingDays,
  });
  return (
    <SectionCard
      className="@container/year"
      title={<span aria-live="polite">{year}</span>}
      action={
        <div className="flex items-center gap-1">
          <IconButton
            label="Previous year"
            variant="outline"
            disabled={year <= firstYear}
            onClick={() => setYear(year - 1)}
          >
            <AltArrowLeftIcon aria-hidden className="rtl:rotate-180" />
          </IconButton>
          <IconButton
            label="Next year"
            variant="outline"
            disabled={year > thisYear}
            onClick={() => setYear(year + 1)}
          >
            <AltArrowRightIcon aria-hidden className="rtl:rotate-180" />
          </IconButton>
        </div>
      }
    >
      <p className="sr-only">
        {live.length === 0
          ? `No leave in ${String(year)}.`
          : `Leave in ${String(year)}: ${live.map(runText).join("; ")}.`}
      </p>
      <div
        aria-hidden
        className="grid grid-cols-3 gap-x-6 gap-y-5 @lg/year:grid-cols-4 @2xl/year:grid-cols-6"
      >
        {months.map((month) => (
          <Month key={month.name} month={month} highlighted={highlighted} />
        ))}
      </div>
      <Legend live={live} months={months} />
    </SectionCard>
  );
}
