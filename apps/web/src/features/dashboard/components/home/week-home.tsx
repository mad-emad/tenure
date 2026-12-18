"use client";

import type { Route } from "next";
import Link from "next/link";
import type { ReactNode } from "react";
import { Avatar } from "@/components/shared/avatar";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { MoreLink } from "@/components/shared/section-card";
import { linkClasses } from "@/components/ui/focus";
import { formatCount, formatHours } from "@/lib/format";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";
import { longDate } from "../../dashboard-display";
import { occasions, shortList, whenText, workedMinutesAt } from "../../home-model";
import { type EarlierEntry, earlierEntries, weekDays, weekTotal } from "../../home-week";
import { dayFigure, dayLine } from "../../home-words";
import type { HomeData, HomeDesignProps } from "./home-data";
import { BalanceBars, CountLink, OccasionRows, RequestRows } from "./home-rows";
import { WeekRibbon } from "./week-ribbon";

// Design 4, "Week": everything placed in time. The week is the picture (seven bars, Monday to
// Sunday, today in ink), and under it the same axis goes on as three lanes: what happened
// earlier, what stands today and what is ahead.
export function WeekHome({ data, checkIn: CheckIn }: HomeDesignProps) {
  const marks = occasions(data.home.today, data.holidays, data.home.celebrations);
  return (
    <Page>
      <header className="flex flex-col gap-1">
        <p className="text-sm text-muted-foreground">{longDate(data.home.today)}</p>
        <h1 className="text-3xl font-semibold tracking-tight text-balance md:text-4xl">
          {data.greeting}, {data.first}
        </h1>
      </header>
      <ThisWeek
        data={data}
        marks={marks}
        action={<CheckIn today={data.today} className="min-w-36 self-start" />}
      />
      <div className="grid gap-x-10 gap-y-8 md:grid-cols-3">
        <Lane title="Earlier" className="order-3 md:order-1">
          <Earlier
            entries={earlierEntries(data.home.today, data.announcements, data.home.celebrations)}
          />
          <MoreLink href={routes.announcements} label="All announcements" />
        </Lane>
        <Lane title="Today" now className="order-1 md:order-2">
          <Now data={data} marks={marks.filter((mark) => mark.days === 0)} />
        </Lane>
        <Lane title="Ahead" className="order-2 md:order-3">
          <AheadLane data={data} marks={marks.filter((mark) => mark.days > 0)} />
        </Lane>
      </div>
    </Page>
  );
}

function ThisWeek({
  data,
  marks,
  action,
}: {
  data: HomeData;
  marks: ReturnType<typeof occasions>;
  action: ReactNode;
}) {
  const shift = data.attendance.shift;
  const week = weekDays({
    today: data.home.today,
    days: data.attendance.days,
    shift,
    holidays: data.holidays,
    liveMinutes: workedMinutesAt(data.today, data.now),
  });
  const total = weekTotal(week);
  const { figure, note } = dayFigure(data.today, shift, data.now, data.timeZone);
  return (
    <section className="grid gap-8 rounded-xl bg-card p-5 md:p-8 lg:grid-cols-[17rem_minmax(0,1fr)] lg:gap-12">
      <div className="flex flex-col gap-3">
        <p className="text-5xl font-semibold tracking-tight tabular-nums" aria-live="polite">
          {figure}
        </p>
        <p className="text-sm text-muted-foreground">{note}</p>
        <p className="text-sm text-pretty">{dayLine(data.today, shift, data.timeZone)}</p>
        {action}
      </div>
      <div className="flex min-w-0 flex-col gap-4">
        <WeekRibbon days={week} marks={marks} />
        <p className="border-t pt-3 text-sm text-muted-foreground">
          {total.days === 0
            ? "No hours recorded this week yet."
            : `${formatHours(total.minutes)} this week, over ${formatCount(total.days, "day", "days")}.`}{" "}
          <Link href={routes.attendance} className={linkClasses}>
            My attendance
          </Link>
        </p>
      </div>
    </section>
  );
}

// One stretch of the time axis: a hairline with its dot, in ink for today.
function Lane({
  title,
  now = false,
  className,
  children,
}: {
  title: string;
  now?: boolean;
  className?: string;
  children: ReactNode;
}) {
  return (
    <section className={cn("relative flex min-w-0 flex-col gap-4 border-t pt-5", className)}>
      <span
        aria-hidden
        className={cn(
          "absolute start-0 top-0 size-2.5 -translate-y-1/2 rounded-full",
          now ? "bg-foreground" : "border bg-background",
        )}
      />
      <h2 className={cn("text-sm font-semibold", now ? "" : "text-muted-foreground")}>{title}</h2>
      {children}
    </section>
  );
}

function Quiet({ children }: { children: ReactNode }) {
  return <p className="text-sm text-muted-foreground">{children}</p>;
}

function entryHref(entry: EarlierEntry): Route {
  return entry.announcementId === null
    ? routes.person(entry.person?.employeeId ?? "")
    : routes.announcement(entry.announcementId);
}

function Earlier({ entries }: { entries: EarlierEntry[] }) {
  if (entries.length === 0) {
    return <Quiet>Nothing new lately.</Quiet>;
  }
  return (
    <ul className="flex flex-col divide-y">
      {entries.map((entry) => (
        <li key={entry.key} className="flex items-center gap-3 py-2.5 text-sm first:pt-0">
          <span className="flex min-w-0 flex-1 flex-col gap-0.5">
            <Link href={entryHref(entry)} className={cn(linkClasses, "truncate")}>
              {entry.title}
            </Link>
            <span className="truncate text-xs text-muted-foreground">
              {entry.note},{" "}
              {entry.days === null ? (
                <DateText value={entry.at} show="relative" />
              ) : (
                whenText(entry.days)
              )}
            </span>
          </span>
          {entry.person === null ? null : (
            <Avatar
              name={entry.person.name}
              pictureUrl={entry.person.pictureUrl}
              size={32}
              decorative
            />
          )}
        </li>
      ))}
    </ul>
  );
}

// Today's lane: what waits for the person (DASH-25), then their own requests (DASH-22), then
// whoever celebrates today (DASH-26).
function Now({ data: { home }, marks }: { data: HomeData; marks: ReturnType<typeof occasions> }) {
  return (
    <>
      {home.waitingForYou === null ? null : (
        <CountLink
          href={routes.team.approvals}
          count={home.waitingForYou}
          label="Requests from your team"
          className="hover:underline"
        />
      )}
      {home.feedbackRequests === 0 ? null : (
        <CountLink
          href={routes.feedbackRequests}
          count={home.feedbackRequests}
          label="Feedback requests"
          className="hover:underline"
        />
      )}
      {home.myRequests.length === 0 ? (
        <Quiet>None of your requests are waiting.</Quiet>
      ) : (
        <RequestRows requests={home.myRequests} />
      )}
      {home.myRequestsTotal > home.myRequests.length ? (
        <Quiet>{home.myRequestsTotal} of your requests are waiting in all.</Quiet>
      ) : null}
      {marks.length === 0 ? null : <OccasionRows items={marks} leaf="bg-card" />}
    </>
  );
}

// The lane ahead: holidays and celebrations in date order, and the leave that can be booked.
function AheadLane({ data, marks }: { data: HomeData; marks: ReturnType<typeof occasions> }) {
  return (
    <>
      {marks.length === 0 ? (
        <Quiet>No holidays or celebrations ahead.</Quiet>
      ) : (
        <OccasionRows items={shortList(marks, 6)} leaf="bg-card" />
      )}
      {data.balances.length === 0 ? null : (
        <div className="flex flex-col gap-4 border-t pt-4">
          <h3 className="text-sm font-medium">Leave you can book</h3>
          <BalanceBars rows={data.balances} />
        </div>
      )}
      <MoreLink href={routes.leave} label="Request leave" />
    </>
  );
}
