"use client";

import { AltArrowLeftIcon } from "@solar-icons/react/linear/alt-arrow-left";
import { AltArrowRightIcon } from "@solar-icons/react/linear/alt-arrow-right";
import { type ReactNode, useState } from "react";
import { SectionCard } from "@/components/shared/section-card";
import { TagDot, tagBackgrounds } from "@/components/shared/tag-dot";
import { IconButton } from "@/components/ui/icon-button";
import { useGetMyShift } from "@/lib/api/generated/attendance/attendance";
import type { RequestListItem } from "@/lib/api/generated/model";
import { formatDateRange } from "@/lib/format";
import { cn } from "@/lib/utils";
import { requestsOfYear, type YearDay, type YearMonth, yearMonths } from "../leave-year";

/** The dot of a day without leave: today, a holiday, then past and coming work days. */
function dotClasses(day: YearDay): string {
  if (day.today) {
    return "size-2 bg-foreground @2xl/year:size-2.5";
  }
  if (day.holiday !== null) {
    return "size-2 border border-foreground/60 @2xl/year:size-2.5";
  }
  if (!day.working) {
    return "size-1 bg-foreground/10 @2xl/year:size-1.5";
  }
  return cn("size-1 @2xl/year:size-1.5", day.past ? "bg-foreground/45" : "bg-foreground/25");
}

// One day: a small dot, or a part of a request's run, which reads as one capsule along the week.
// `highlighted` is the request pointed at in the list; the others step back.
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
          "h-1/2 transition-opacity duration-150 ease-out",
          starts && ends ? "mx-auto w-1/2" : starts ? "ms-auto w-3/4" : ends ? "w-3/4" : "w-full",
          starts && "rounded-s-full",
          ends && "rounded-e-full",
          tagBackgrounds[request.policy.color],
          request.status === "waiting" && "opacity-40",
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
      <div className="grid grid-cols-7 gap-y-0.5">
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
    <ul aria-hidden className="flex flex-wrap gap-x-4 gap-y-2 text-xs text-muted-foreground">
      {policies.map((policy) => (
        <LegendItem key={policy.id} mark={<TagDot color={policy.color} />}>
          {policy.name}
        </LegendItem>
      ))}
      {live.some((request) => request.status === "waiting") ? (
        <LegendItem mark={<span className="size-2 rounded-full bg-foreground/35" />}>
          Fainter while waiting
        </LegendItem>
      ) : null}
      {days.some((day) => day.holiday !== null) ? (
        <LegendItem mark={<span className="size-2 rounded-full border border-foreground/60" />}>
          Holiday
        </LegendItem>
      ) : null}
      {days.some((day) => day.today) ? (
        <LegendItem mark={<span className="size-2 rounded-full bg-foreground" />}>Today</LegendItem>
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
        className="grid grid-cols-3 gap-6 rounded-lg bg-background p-4 @lg/year:grid-cols-4 @2xl/year:grid-cols-6"
      >
        {months.map((month) => (
          <Month key={month.name} month={month} highlighted={highlighted} />
        ))}
      </div>
      <Legend live={live} months={months} />
    </SectionCard>
  );
}
