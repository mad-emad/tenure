"use client";

import { BillListIcon } from "@solar-icons/react/linear/bill-list";
import { ClockCircleIcon } from "@solar-icons/react/linear/clock-circle";
import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import { SuitcaseIcon } from "@solar-icons/react/linear/suitcase";
import { WalletMoneyIcon } from "@solar-icons/react/linear/wallet-money";
import type { Route } from "next";
import Link from "next/link";
import type { ReactNode } from "react";
import { Page } from "@/components/shared/page";
import { MoreLink } from "@/components/shared/section-card";
import { focusRing } from "@/components/ui/focus";
import { formatTime } from "@/lib/format";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";
import { longDate } from "../../dashboard-display";
import {
  clockMinutes,
  dayProgress,
  daySpan,
  occasions,
  shortList,
  workedSpans,
} from "../../home-model";
import { dayFigure, dayLine } from "../../home-words";
import { DayArc, arcPoint } from "./day-arc";
import type { HomeData, HomeDesignProps } from "./home-data";
import { AnnouncementRows, BalanceBars, CountLink, OccasionRows, RequestRows } from "./home-rows";

// Design 1, "Daybreak": the working day drawn as one arc, from the shift's start to its end.
// The arc is the page's one bold thing; under it everything else is quiet text on hairlines,
// with no boxes, so the eye goes to the day first and reads the rest as a list.
export function DaybreakHome({ data, checkIn: CheckIn }: HomeDesignProps) {
  return (
    <Page>
      <Hero data={data} action={<CheckIn today={data.today} className="mt-3 min-w-36" />} />
      <Shortcuts />
      <div className="grid gap-x-10 gap-y-8 pt-2 md:grid-cols-2 xl:grid-cols-4">
        <Waiting data={data} />
        <Column title="Leave you can book" link={{ href: routes.leave, label: "Request leave" }}>
          {data.balances.length === 0 ? (
            <Quiet>No leave policy applies to you yet.</Quiet>
          ) : (
            <BalanceBars rows={data.balances} />
          )}
        </Column>
        <ComingUp data={data} />
        <Column
          title="From the company"
          link={{ href: routes.announcements, label: "All announcements" }}
        >
          {data.announcements.length === 0 ? (
            <Quiet>No announcements yet.</Quiet>
          ) : (
            <AnnouncementRows items={data.announcements} />
          )}
        </Column>
      </div>
    </Page>
  );
}

function Hero({ data, action }: { data: HomeData; action: ReactNode }) {
  const shift = data.attendance.shift;
  const span = daySpan(shift);
  const minutes = clockMinutes(data.now, data.timeZone);
  const sun = arcPoint(dayProgress(minutes, span));
  const { figure, note } = dayFigure(data.today, shift, data.now, data.timeZone);
  return (
    <section className="relative isolate overflow-hidden rounded-xl bg-card">
      <div className="grid items-end gap-8 p-5 md:p-8 lg:grid-cols-2 lg:gap-12 lg:p-10">
        <div className="flex flex-col gap-3 lg:pb-8">
          <p className="text-sm text-muted-foreground">{longDate(data.home.today)}</p>
          <h1 className="text-4xl font-semibold tracking-tight text-balance sm:text-5xl">
            {data.greeting}, {data.first}
          </h1>
          <p className="max-w-md text-base text-pretty text-muted-foreground">
            {dayLine(data.today, shift, data.timeZone)}
          </p>
        </div>
        <div className="mx-auto w-full max-w-xl">
          <div className="relative">
            <span
              aria-hidden
              className="pointer-events-none absolute -z-10 size-56 -translate-x-1/2 -translate-y-1/2 rounded-full bg-tag-amber/20 blur-3xl"
              style={{ insetInlineStart: sun.x, top: sun.y }}
            />
            <DayArc span={span} nowMinutes={minutes} worked={workedSpans(data.today, minutes)} />
            <div className="absolute inset-x-0 bottom-0 flex flex-col items-center text-center">
              <p
                className="text-4xl font-semibold tracking-tight tabular-nums sm:text-5xl"
                aria-live="polite"
              >
                {figure}
              </p>
              <p className="mt-1 text-sm text-muted-foreground">{note}</p>
              {action}
            </div>
          </div>
          {shift === null ? null : (
            <p className="mt-3 flex justify-between text-xs text-muted-foreground tabular-nums">
              <span>{formatTime(shift.startTime, data.timeZone)}</span>
              <span>{formatTime(shift.endTime, data.timeZone)}</span>
            </p>
          )}
        </div>
      </div>
    </section>
  );
}

const shortcuts: { href: Route; label: string; icon: SolarIcon; tint: string }[] = [
  { href: routes.leave, label: "Request leave", icon: SuitcaseIcon, tint: "text-tag-emerald" },
  { href: routes.expenseNew, label: "Add an expense", icon: BillListIcon, tint: "text-tag-blue" },
  { href: routes.pay, label: "My pay", icon: WalletMoneyIcon, tint: "text-tag-violet" },
  {
    href: routes.attendance,
    label: "My attendance",
    icon: ClockCircleIcon,
    tint: "text-tag-amber",
  },
];

function Shortcuts() {
  return (
    <nav aria-label="Shortcuts" className="grid grid-cols-2 gap-2 lg:grid-cols-4">
      {shortcuts.map(({ href, label, icon: Icon, tint }) => (
        <Link
          key={href}
          href={href}
          className={cn(
            "flex h-12 items-center gap-3 rounded-xl bg-card px-4 text-sm font-medium transition-colors duration-150 ease-out hover:bg-muted",
            focusRing,
          )}
        >
          <Icon aria-hidden className={cn("size-5 shrink-0", tint)} />
          <span className="truncate">{label}</span>
        </Link>
      ))}
    </nav>
  );
}

function Column({
  title,
  link,
  children,
}: {
  title: string;
  link?: { href: Route; label: string };
  children: ReactNode;
}) {
  return (
    <section className="flex min-w-0 flex-col gap-4 border-t pt-4">
      <h2 className="text-sm font-semibold">{title}</h2>
      {children}
      {link === undefined ? null : <MoreLink href={link.href} label={link.label} />}
    </section>
  );
}

function Quiet({ children }: { children: ReactNode }) {
  return <p className="text-sm text-muted-foreground">{children}</p>;
}

// What waits: for the person's decision first (DASH-25), then their own requests (DASH-22).
function Waiting({ data: { home } }: { data: HomeData }) {
  return (
    <Column title="Waiting">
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
    </Column>
  );
}

function ComingUp({ data }: { data: HomeData }) {
  const items = occasions(data.home.today, data.holidays, data.home.celebrations).filter(
    (entry) => entry.days >= 0,
  );
  return (
    <Column title="Coming up" link={{ href: routes.attendance, label: "My attendance" }}>
      {items.length === 0 ? (
        <Quiet>No holidays or celebrations ahead.</Quiet>
      ) : (
        <OccasionRows items={shortList(items, 6)} leaf="bg-card" />
      )}
    </Column>
  );
}
