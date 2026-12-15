"use client";

import { CakeIcon } from "@solar-icons/react/linear/cake";
import { MedalRibbonIcon } from "@solar-icons/react/linear/medal-ribbon";
import { CalendarIcon } from "@solar-icons/react/linear/calendar";
import { CalendarXIcon } from "@solar-icons/react/linear/calendar-x";
import { ConfettiIcon } from "@solar-icons/react/linear/confetti";
import { InboxIcon } from "@solar-icons/react/linear/inbox";
import { MegaphoneIcon } from "@solar-icons/react/linear/megaphone";
import { SuitcaseIcon } from "@solar-icons/react/linear/suitcase";
import Link from "next/link";
import { EmptyState } from "@/components/shared/empty-state";
import { DateText, Duration } from "@/components/shared/format";
import { TagDot } from "@/components/shared/tag-dot";
import { UserCell } from "@/components/shared/user-cell";
import { useListAnnouncements } from "@/lib/api/generated/announcements/announcements";
import { useGetMyShift } from "@/lib/api/generated/attendance/attendance";
import { useGetMyLeaveBalances } from "@/lib/api/generated/leave/leave";
import type { GetMyHomeCelebration, GetMyHomeResponse } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import {
  celebrationText,
  requestHref,
  requestKindText,
  requestListHref,
  upcomingHolidays,
} from "../dashboard-display";
import { Skeleton } from "@/components/ui/skeleton";
import { linkClasses } from "@/components/ui/focus";
import { cn } from "@/lib/utils";
import {
  LineSkeleton,
  QuerySection,
  RowList,
  RowsSkeleton,
  SectionCard,
  useArrived,
} from "@/components/shared/section-card";

// Leave balances (DASH-21): what the person may book now under each policy that applies.
export function BalancesCard() {
  const balances = useGetMyLeaveBalances();
  return (
    <QuerySection
      title="Leave balances"
      icon={SuitcaseIcon}
      link={{ href: routes.leave, label: "Request leave" }}
      query={balances}
      skeleton={<RowsSkeleton rows={2} shape="pair" />}
    >
      {(data) => {
        const rows = data.policies.filter((row) => row.figures !== null);
        if (rows.length === 0) {
          return <EmptyState icon={SuitcaseIcon} title="No leave policy applies to you yet." />;
        }
        return (
          <RowList as="dl">
            {rows.map((row) => (
              <div
                key={row.policy.id}
                className="flex items-baseline justify-between gap-4 py-2 text-sm"
              >
                <dt className="flex min-w-0 items-center gap-2">
                  <TagDot color={row.policy.color} />
                  <span className="truncate">{row.policy.name}</span>
                </dt>
                <dd className="font-medium">
                  <Duration days={row.figures?.availableNow ?? 0} />
                </dd>
              </div>
            ))}
          </RowList>
        );
      }}
    </QuerySection>
  );
}

// My requests (DASH-22): the latest 5 waiting items, the count and, past 5, each module's list. Until
// the home has loaded, the title stands and its count and rows are placeholders.
export function MyRequestsCard({ home }: { home: GetMyHomeResponse | undefined }) {
  const arrived = useArrived(home === undefined);
  if (home === undefined) {
    return (
      <SectionCard title="My requests" icon={InboxIcon} action={<LineSkeleton className="w-16" />}>
        <RowsSkeleton rows={3} shape="stacked" />
      </SectionCard>
    );
  }
  return (
    <SectionCard
      title="My requests"
      icon={InboxIcon}
      arrived={arrived}
      action={
        <span className="text-sm text-muted-foreground tabular-nums">
          {home.myRequestsTotal} waiting
        </span>
      }
    >
      {home.myRequests.length === 0 ? (
        <EmptyState icon={InboxIcon} title="None of your requests are waiting." />
      ) : (
        <RowList>
          {home.myRequests.map((request) => (
            <li key={request.id} className="flex flex-col gap-1 py-2 text-sm">
              <Link
                href={requestHref(request.kind, request.id)}
                className={cn(linkClasses, "truncate")}
              >
                {request.title}
              </Link>
              <span className="text-xs text-muted-foreground">
                {requestKindText(request.kind)} · sent{" "}
                <DateText value={request.submittedAt} show="relative" />
              </span>
            </li>
          ))}
        </RowList>
      )}
      {/* Where the rest are, once the rows above no longer hold them all. */}
      {home.myRequestsTotal <= home.myRequests.length ? null : (
        <ul aria-label="Waiting by kind" className="flex flex-wrap gap-x-4 gap-y-1 text-sm">
          {home.myRequestCounts.map((count) => (
            <li key={count.kind}>
              <Link href={requestListHref(count.kind)} className={linkClasses}>
                {requestKindText(count.kind)}: <span className="tabular-nums">{count.count}</span>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </SectionCard>
  );
}

// Announcements (DASH-23): the 3 newest the person can see.
export function AnnouncementsCard() {
  const announcements = useListAnnouncements({ pageSize: 3 });
  return (
    <QuerySection
      title="Announcements"
      icon={MegaphoneIcon}
      link={{ href: routes.announcements, label: "All announcements" }}
      query={announcements}
      skeleton={<RowsSkeleton rows={3} shape="stacked" />}
    >
      {(data) =>
        data.items.length === 0 ? (
          <EmptyState icon={MegaphoneIcon} title="No announcements yet." />
        ) : (
          <RowList>
            {data.items.map((item) => (
              <li key={item.id} className="flex flex-col gap-1 py-2 text-sm">
                <Link href={routes.announcement(item.id)} className={cn(linkClasses, "truncate")}>
                  {item.title}
                </Link>
                <span className="text-xs text-muted-foreground">
                  {item.authorName} · <DateText value={item.createdAt} show="relative" />
                </span>
              </li>
            ))}
          </RowList>
        )
      }
    </QuerySection>
  );
}

// Upcoming holidays (DASH-24): the next 3 holidays of the person's shift, from today on.
// It needs the home's today as well as the shift, so it waits for both.
export function HolidaysCard({ today }: { today: string | undefined }) {
  const shift = useGetMyShift();
  return (
    <QuerySection
      title="Upcoming holidays"
      icon={CalendarIcon}
      link={{ href: routes.attendance, label: "My attendance" }}
      query={today === undefined ? { ...shift, isPending: true } : shift}
      skeleton={<RowsSkeleton rows={3} shape="pair" />}
    >
      {(data) => {
        const next = upcomingHolidays(data.holidays, today ?? "");
        if (next.length === 0) {
          return <EmptyState icon={CalendarXIcon} title="No upcoming holidays." />;
        }
        return (
          <RowList as="dl">
            {next.map((holiday) => (
              <div
                key={holiday.date}
                className="flex items-baseline justify-between gap-4 py-2 text-sm"
              >
                <dt className="min-w-0 truncate">{holiday.name}</dt>
                <dd className="text-muted-foreground">
                  <DateText value={holiday.date} show="short" />
                </dd>
              </div>
            ))}
          </RowList>
        );
      }}
    </QuerySection>
  );
}

const celebrationRow = "border-t py-2 first:border-t-0 sm:nth-2:border-t-0";

// Celebrations (DASH-26): day and month only, never a year, an age or years of service.
export function CelebrationsCard({
  celebrations,
}: {
  celebrations: GetMyHomeCelebration[] | undefined;
}) {
  const arrived = useArrived(celebrations === undefined);
  return (
    <SectionCard
      title="Celebrations"
      icon={ConfettiIcon}
      link={{ href: routes.people, label: "People" }}
      arrived={arrived}
    >
      {celebrations === undefined ? (
        <PeopleSkeleton />
      ) : celebrations.length === 0 ? (
        <EmptyState icon={ConfettiIcon} title="No birthdays or work anniversaries this week." />
      ) : (
        // Two columns where the card is wide: the list is short names, not long lines. A hairline
        // sits between rows only, as in every card list (UI-74).
        <ul className="-my-2 grid grid-cols-1 gap-x-6 sm:grid-cols-2">
          {celebrations.map((entry) => (
            <li
              key={`${entry.employeeId}-${entry.kind}`}
              className={cn(celebrationRow, "flex items-center justify-between gap-3")}
            >
              <UserCell
                person={{
                  displayName: entry.name,
                  pictureUrl: entry.pictureUrl,
                  secondary: celebrationText(entry.kind, entry.month, entry.day),
                }}
                href={routes.person(entry.employeeId)}
              />
              {/* The occasion at a glance; the text beside the name already says it. */}
              {entry.kind === "birthday" ? (
                <CakeIcon aria-hidden className="size-4 shrink-0 text-muted-foreground" />
              ) : (
                <MedalRibbonIcon aria-hidden className="size-4 shrink-0 text-muted-foreground" />
              )}
            </li>
          ))}
        </ul>
      )}
    </SectionCard>
  );
}

// Six people as the celebrations list draws them: a 32 px avatar beside a name and a detail line.
const people = ["p1", "p2", "p3", "p4", "p5", "p6"] as const;
function PeopleSkeleton() {
  return (
    <div aria-hidden className="-my-2 grid grid-cols-1 gap-x-6 sm:grid-cols-2">
      {people.map((key) => (
        <div key={key} className={cn(celebrationRow, "flex items-center gap-2")}>
          <Skeleton className="size-8 shrink-0 rounded-full" />
          <span className="flex min-w-0 flex-1 flex-col">
            <LineSkeleton className="w-28" />
            <LineSkeleton size="xs" className="w-36" />
          </span>
        </div>
      ))}
    </div>
  );
}
