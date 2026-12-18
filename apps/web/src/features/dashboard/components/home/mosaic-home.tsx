"use client";

import { BillListIcon } from "@solar-icons/react/linear/bill-list";
import { CalendarIcon } from "@solar-icons/react/linear/calendar";
import { ConfettiIcon } from "@solar-icons/react/linear/confetti";
import { InboxIcon } from "@solar-icons/react/linear/inbox";
import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import { SuitcaseIcon } from "@solar-icons/react/linear/suitcase";
import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import type { Route } from "next";
import Link from "next/link";
import type { ReactNode } from "react";
import { Avatar } from "@/components/shared/avatar";
import { DateText, Duration } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { tagBackgrounds } from "@/components/shared/tag-dot";
import { focusRing } from "@/components/ui/focus";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";
import { longDate } from "../../dashboard-display";
import { nextHoliday, occasions } from "../../home-model";
import type { HomeData, HomeDesignProps } from "./home-data";
import { occasionText, RequestRows } from "./home-rows";
import { DayMarks, NewsTile, TodayTile } from "./mosaic-tiles";

// Design 2, "Mosaic": the home as tiles of different sizes, each one figure or one small
// picture, so the whole day reads at a glance. One tile is inverted (today) and a few carry a
// colour of the tag palette; the rest stay quiet so the colours mean something.
export function MosaicHome({ data, checkIn: CheckIn }: HomeDesignProps) {
  return (
    <Page>
      <div className="grid grid-cols-2 gap-3 md:auto-rows-[minmax(8.5rem,auto)] md:grid-cols-4 xl:grid-cols-6">
        <header className="col-span-2 flex flex-col justify-end gap-1 p-1 max-md:pb-2 md:pe-6 xl:col-span-2">
          <p className="text-sm text-muted-foreground">{longDate(data.home.today)}</p>
          <h1 className="text-3xl font-semibold tracking-tight text-balance md:text-4xl">
            {data.greeting}, {data.first}
          </h1>
        </header>
        <TodayTile
          data={data}
          action={<CheckIn today={data.today} variant="secondary" className="min-w-32" />}
        />
        <WaitingTile data={data} />
        <HolidayTile data={data} />
        <LeaveTile data={data} />
        <MonthTile data={data} />
        <PeopleTile data={data} />
        <NewsTile items={data.announcements} />
        <RequestsTile data={data} />
      </div>
    </Page>
  );
}

const tileLink = cn(
  "flex min-h-34 flex-col justify-between gap-3 rounded-xl p-4 transition-opacity duration-150 ease-out hover:opacity-85 md:p-5",
  focusRing,
);

// A small tile that is one link: what it is and its mark on top, the figure and its words below.
function FigureTile({
  href,
  title,
  icon: Icon,
  tone,
  children,
}: {
  href: Route;
  title: string;
  icon: SolarIcon;
  tone: string;
  children: ReactNode;
}) {
  return (
    <Link href={href} className={cn(tileLink, tone)}>
      <span className="flex items-center justify-between gap-2 text-sm font-medium">
        <span className="truncate">{title}</span>
        <Icon aria-hidden className="size-5 shrink-0" />
      </span>
      <span className="flex flex-col gap-0.5 text-foreground">{children}</span>
    </Link>
  );
}

const figure = "text-4xl leading-none font-semibold tracking-tight tabular-nums";
const words = "line-clamp-2 text-sm text-pretty text-muted-foreground";

// For a person with reports, what waits for their decision (DASH-25); for everyone else, how
// many of their own requests wait (DASH-22).
function WaitingTile({ data: { home } }: { data: HomeData }) {
  const mine = home.waitingForYou === null;
  return (
    <FigureTile
      href={mine ? routes.leave : routes.team.approvals}
      title={mine ? "My requests" : "For you"}
      icon={InboxIcon}
      tone="bg-tag-amber/15 text-tag-amber"
    >
      <span className={figure}>{mine ? home.myRequestsTotal : home.waitingForYou}</span>
      <span className={words}>{mine ? "waiting for an answer" : "waiting for your decision"}</span>
    </FigureTile>
  );
}

function HolidayTile({ data }: { data: HomeData }) {
  const next = nextHoliday(data.holidays, data.home.today);
  return (
    <FigureTile
      href={routes.attendance}
      title="Next holiday"
      icon={CalendarIcon}
      tone="bg-tag-emerald/15 text-tag-emerald"
    >
      {next === null ? (
        <span className={words}>No holidays ahead</span>
      ) : (
        <>
          <span className={figure}>
            {next.days}
            <span className="ms-1.5 text-sm font-medium tracking-normal">
              {next.days === 1 ? "day" : "days"}
            </span>
          </span>
          <span className={words}>
            {next.name}, <DateText value={next.date} show="short" />
          </span>
        </>
      )}
    </FigureTile>
  );
}

// Leave to book now (DASH-21): a figure for each policy over the share of its year still free.
function LeaveTile({ data }: { data: HomeData }) {
  const rows = data.balances.slice(0, 3);
  return (
    <Link
      href={routes.leave}
      className={cn(tileLink, "col-span-2 bg-card hover:bg-muted hover:opacity-100")}
    >
      <span className="flex items-center justify-between gap-2 text-sm font-medium">
        Leave you can book
        <SuitcaseIcon aria-hidden className="size-5 shrink-0 text-muted-foreground" />
      </span>
      {rows.length === 0 ? (
        <span className={words}>No leave policy applies to you yet.</span>
      ) : (
        <span className="flex gap-5">
          {rows.map((row) => (
            <span key={row.id} className="flex min-w-0 flex-1 flex-col gap-1.5">
              <span className="text-2xl leading-none font-semibold tabular-nums">
                <Duration days={row.available} />
              </span>
              <span className="h-1.5 overflow-hidden rounded-full bg-background">
                <span
                  className={cn("block h-full rounded-full", tagBackgrounds[row.color])}
                  style={{ width: `${String(Math.round((row.share ?? 1) * 100))}%` }}
                />
              </span>
              <span className={words}>{row.name}</span>
            </span>
          ))}
        </span>
      )}
    </Link>
  );
}

function MonthTile({ data: { attendance } }: { data: HomeData }) {
  const { percentage } = attendance.summary;
  return (
    <FigureTile
      href={routes.attendance}
      title="Attendance"
      icon={UsersGroupRoundedIcon}
      tone="bg-tag-blue/15 text-tag-blue"
    >
      <DayMarks days={attendance.days} />
      <span className="mt-2 text-2xl leading-none font-semibold tabular-nums">
        {percentage === null ? "–" : `${String(Math.round(percentage))}%`}
      </span>
      <span className={words}>of the last 30 days</span>
    </FigureTile>
  );
}

// Celebrations (DASH-26): the faces first, then the nearest one in words. Today's and the
// coming ones lead; last week's show only when nothing is ahead.
function PeopleTile({ data: { home } }: { data: HomeData }) {
  const all = occasions(home.today, [], home.celebrations);
  const ahead = all.filter((entry) => entry.days >= 0);
  const shown = ahead.length === 0 ? all.toReversed() : ahead;
  const [first] = shown;
  return (
    <FigureTile
      href={routes.people}
      title="Celebrations"
      icon={ConfettiIcon}
      tone="bg-tag-pink/15 text-tag-pink"
    >
      {first === undefined ? (
        <span className={words}>None this week</span>
      ) : (
        <>
          <span className="flex">
            {shown.slice(0, 4).map((entry) => (
              <Avatar
                key={entry.key}
                name={entry.title}
                pictureUrl={entry.person?.pictureUrl ?? null}
                size={32}
                decorative
                className="-me-2 ring-2 ring-background"
              />
            ))}
          </span>
          <span className="mt-2 truncate text-sm font-medium">{first.title}</span>
          <span className={words}>{occasionText(first)}</span>
        </>
      )}
    </FigureTile>
  );
}

const newRequest = cn(
  "flex h-9 items-center gap-2 rounded-full bg-background px-3.5 text-sm font-medium transition-colors duration-150 ease-out hover:bg-muted",
  focusRing,
);

// What the person sent that still waits (DASH-22), and the two requests they send most often.
function RequestsTile({ data: { home } }: { data: HomeData }) {
  return (
    <section
      aria-label="My requests"
      className="col-span-2 flex flex-col gap-4 rounded-xl bg-card p-5 md:row-span-2 md:p-6 xl:col-span-3"
    >
      <h2 className="flex items-baseline justify-between gap-4 text-sm font-medium">
        My requests
        <span className="font-normal text-muted-foreground tabular-nums">
          {home.myRequestsTotal} waiting
        </span>
      </h2>
      {home.myRequests.length === 0 ? (
        <p className="text-sm text-muted-foreground">None of your requests are waiting.</p>
      ) : (
        <RequestRows requests={home.myRequests} />
      )}
      <p className="mt-auto flex flex-wrap gap-2 border-t pt-4">
        <Link href={routes.leave} className={newRequest}>
          <SuitcaseIcon aria-hidden className="size-4 text-tag-emerald" />
          Request leave
        </Link>
        <Link href={routes.expenseNew} className={newRequest}>
          <BillListIcon aria-hidden className="size-4 text-tag-blue" />
          Add an expense
        </Link>
      </p>
    </section>
  );
}
