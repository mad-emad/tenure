"use client";

import { AltArrowRightIcon } from "@solar-icons/react/linear/alt-arrow-right";
import type { Route } from "next";
import { type ComponentType, useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { Card, CardLink } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { useGetMyAttendance } from "@/lib/api/generated/attendance/attendance";
import { useGetMyHome } from "@/lib/api/generated/dashboard/dashboard";
import type { GetMyHomeResponse, TodayResponse } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { greeting, longDate } from "../dashboard-display";
import {
  AnnouncementsCard,
  BalancesCard,
  CelebrationsCard,
  HolidaysCard,
  MyRequestsCard,
} from "./home-cards";
import { LineSkeleton } from "@/components/shared/section-card";
import { DesignSwitcher } from "./home/design-switcher";
import { DesignedHome } from "./home/designed-home";
import type { CheckInButton } from "./home/home-data";
import { useHomeDesign } from "./home/use-home-design";

// The employee home (02-rules/dashboard-and-activity.md DASH-20 to DASH-26). The check-in card
// belongs to Attendance, so the route passes it in as `checkInCard` (a feature never imports
// another); every other card reads its module's own endpoint.
//
// Layout: a main column (today, then what the person sent and what the company said) and, from
// `xl`, a rail of short things to glance at (what waits for them, balances, holidays).
// Below `xl` the rail follows the main column; two cards share a row from `lg`, where each
// still has room for a name and a date on one line.
type CheckInCard = ComponentType<{ today: TodayResponse }>;

// While a home design is being chosen, the page shows the one picked in the row above it: the
// page as it was, or one of the five new designs, each drawing the same reads.
export function HomePage({
  checkInCard,
  checkInButton,
}: {
  checkInCard: CheckInCard;
  checkInButton: CheckInButton;
}) {
  const [design, choose] = useHomeDesign();
  return (
    <>
      <DesignSwitcher design={design} onChoose={choose} />
      {design === "current" ? (
        <CurrentHome checkInCard={checkInCard} />
      ) : (
        <DesignedHome design={design} checkIn={checkInButton} />
      )}
    </>
  );
}

function CurrentHome({ checkInCard }: { checkInCard: CheckInCard }) {
  const { user, organization } = useSession();
  const home = useGetMyHome();
  // Read once when the page opens: the greeting need not change while it stays open.
  const [openedAt] = useState(() => new Date());

  if (home.isError) {
    return (
      <Page>
        <PageHeader title="Home" />
        <ErrorState variant="page" error={home.error} onRetry={() => void home.refetch()} />
      </Page>
    );
  }
  const first = user.displayName.trim().split(/\s+/)[0] ?? user.displayName;
  // While the home loads, the page is already drawn: the greeting, every card's title and
  // link, and placeholders only where its data will go, each the size of what replaces it.
  const data = home.data;
  return (
    <Page busy={data === undefined}>
      <PageHeader
        title={`${greeting(openedAt, organization.timeZone)}, ${first}`}
        description={
          data === undefined ? (
            <Skeleton className="inline-block h-3 w-36 align-middle" />
          ) : (
            longDate(data.today)
          )
        }
      />
      <div className="grid grid-cols-1 gap-4 xl:grid-cols-3">
        <div className="flex min-w-0 flex-col gap-4 xl:col-span-2">
          <TodaySection checkInCard={checkInCard} />
          <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
            <MyRequestsCard home={data} />
            <AnnouncementsCard />
          </div>
          <CelebrationsCard celebrations={data?.celebrations} />
        </div>
        <aside
          aria-label="At a glance"
          className="grid min-w-0 grid-cols-1 content-start gap-4 lg:grid-cols-2 xl:grid-cols-1"
        >
          {data === undefined ? <ForYouSkeleton /> : <ForYou home={data} />}
          <BalancesCard />
          <HolidaysCard today={data?.today} />
        </aside>
      </div>
    </Page>
  );
}

// Today (DASH-20): Attendance's check-in card over the person's own attendance.
function TodaySection({ checkInCard: CheckIn }: { checkInCard: CheckInCard }) {
  const attendance = useGetMyAttendance();
  if (attendance.isPending) {
    // As the check-in card lays out: the date over the state, and the 40 px button at the end.
    return (
      <Card aria-hidden className="md:flex-row md:items-center md:justify-between">
        <span className="flex flex-col gap-1">
          <LineSkeleton className="w-32" />
          <span className="flex h-8 items-center">
            <Skeleton className="h-6 w-40" />
          </span>
        </span>
        <Skeleton className="h-10 w-full md:w-28" />
      </Card>
    );
  }
  if (attendance.isError) {
    return (
      <Card>
        <ErrorState error={attendance.error} onRetry={() => void attendance.refetch()} />
      </Card>
    );
  }
  return <CheckIn today={attendance.data.today} />;
}

// Waiting for you and Feedback requests (DASH-25): only for the people they concern, as rows
// that open the list where the person acts.
function ForYou({ home }: { home: GetMyHomeResponse }) {
  if (home.waitingForYou === null && home.feedbackRequests === 0) {
    return null;
  }
  return (
    <section
      aria-label="Waiting for you"
      className="flex flex-col gap-2 lg:col-span-2 xl:col-span-1"
    >
      {home.waitingForYou === null ? null : (
        <ActionRow
          href={routes.team.approvals}
          count={home.waitingForYou}
          title="Waiting for you"
        />
      )}
      {home.feedbackRequests === 0 ? null : (
        <ActionRow
          href={routes.feedbackRequests}
          count={home.feedbackRequests}
          title="Feedback requests"
        />
      )}
    </section>
  );
}

// The rail's first row while the home loads: most people who open it have something waiting.
function ForYouSkeleton() {
  return (
    <div aria-hidden className="flex flex-col gap-2 lg:col-span-2 xl:col-span-1">
      <div className="flex items-center gap-3 rounded-xl bg-card p-2.5 pe-4">
        <Skeleton className="size-10 shrink-0" />
        <LineSkeleton className="w-28" />
      </div>
    </div>
  );
}

// One row: the count in a tile, what it is, and a chevron. The tile sits 10 px inside the
// 20 px card, so its radius is 10 px (`rounded-md`), concentric with the card (UI-13).
function ActionRow({ href, count, title }: { href: Route; count: number; title: string }) {
  return (
    <CardLink href={href} className="flex-row items-center gap-3 p-2.5 pe-4">
      <span className="flex size-10 shrink-0 items-center justify-center rounded-md bg-background text-base font-semibold tabular-nums">
        {count}
      </span>
      <span className="min-w-0 flex-1 truncate text-sm font-medium">{title}</span>
      <AltArrowRightIcon
        aria-hidden
        className="size-4 shrink-0 text-muted-foreground rtl:rotate-180"
      />
    </CardLink>
  );
}
