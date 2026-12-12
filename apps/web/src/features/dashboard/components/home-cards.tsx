"use client";

import {
  CalendarHeartIcon,
  CalendarOffIcon,
  InboxIcon,
  MegaphoneIcon,
  PalmtreeIcon,
} from "lucide-react";
import Link from "next/link";
import { EmptyState } from "@/components/shared/empty-state";
import { DateText, Duration } from "@/components/shared/format";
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
import { QuerySection, SectionCard } from "./section-card";

const linkClass =
  "rounded-sm font-medium underline-offset-4 outline-none hover:underline focus-visible:ring-2 focus-visible:ring-ring";

// Leave balances (DASH-21): what the person may book now under each policy that applies.
export function BalancesCard() {
  const balances = useGetMyLeaveBalances();
  return (
    <QuerySection
      title="Leave balances"
      link={{ href: routes.leave, label: "Request leave" }}
      query={balances}
    >
      {(data) => {
        const rows = data.policies.filter((row) => row.figures !== null);
        if (rows.length === 0) {
          return <EmptyState icon={PalmtreeIcon} title="No leave policy applies to you yet." />;
        }
        return (
          <dl className="flex flex-col divide-y">
            {rows.map((row) => (
              <div
                key={row.policy.id}
                className="flex items-baseline justify-between gap-4 py-2 text-sm"
              >
                <dt className="min-w-0 truncate">{row.policy.name}</dt>
                <dd className="font-medium">
                  <Duration days={row.figures?.availableNow ?? 0} />
                </dd>
              </div>
            ))}
          </dl>
        );
      }}
    </QuerySection>
  );
}

// My requests (DASH-22): the latest 5 waiting items, the count, and each module's list.
export function MyRequestsCard({ home }: { home: GetMyHomeResponse }) {
  return (
    <SectionCard
      title="My requests"
      action={
        <span className="text-sm text-muted-foreground tabular-nums">
          {home.myRequestsTotal} waiting
        </span>
      }
    >
      {home.myRequests.length === 0 ? (
        <EmptyState icon={InboxIcon} title="None of your requests are waiting." />
      ) : (
        <ul className="flex flex-col divide-y">
          {home.myRequests.map((request) => (
            <li key={request.id} className="flex flex-col gap-1 py-2 text-sm">
              <Link
                href={requestHref(request.kind, request.id)}
                className={`${linkClass} truncate`}
              >
                {request.title}
              </Link>
              <span className="text-xs text-muted-foreground">
                {requestKindText(request.kind)} · sent{" "}
                <DateText value={request.submittedAt} show="relative" />
              </span>
            </li>
          ))}
        </ul>
      )}
      {home.myRequestCounts.length === 0 ? null : (
        <ul aria-label="Waiting by kind" className="mt-2 flex flex-wrap gap-x-4 gap-y-1 text-sm">
          {home.myRequestCounts.map((count) => (
            <li key={count.kind}>
              <Link href={requestListHref(count.kind)} className={linkClass}>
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
      link={{ href: routes.announcements, label: "All announcements" }}
      query={announcements}
    >
      {(data) =>
        data.items.length === 0 ? (
          <EmptyState icon={MegaphoneIcon} title="No announcements yet." />
        ) : (
          <ul className="flex flex-col divide-y">
            {data.items.map((item) => (
              <li key={item.id} className="flex flex-col gap-1 py-2 text-sm">
                <Link href={routes.announcement(item.id)} className={`${linkClass} truncate`}>
                  {item.title}
                </Link>
                <span className="text-xs text-muted-foreground">
                  {item.authorName} · <DateText value={item.createdAt} show="relative" />
                </span>
              </li>
            ))}
          </ul>
        )
      }
    </QuerySection>
  );
}

// Upcoming holidays (DASH-24): the next 3 holidays of the person's shift, from today on.
export function HolidaysCard({ today }: { today: string }) {
  const shift = useGetMyShift();
  return (
    <QuerySection
      title="Upcoming holidays"
      link={{ href: routes.attendance, label: "My attendance" }}
      query={shift}
    >
      {(data) => {
        const next = upcomingHolidays(data.holidays, today);
        if (next.length === 0) {
          return <EmptyState icon={CalendarOffIcon} title="No upcoming holidays." />;
        }
        return (
          <dl className="flex flex-col divide-y">
            {next.map((holiday) => (
              <div
                key={holiday.date}
                className="flex items-baseline justify-between gap-4 py-2 text-sm"
              >
                <dt className="min-w-0 truncate">{holiday.name}</dt>
                <dd className="text-muted-foreground">
                  <DateText value={holiday.date} />
                </dd>
              </div>
            ))}
          </dl>
        );
      }}
    </QuerySection>
  );
}

// Celebrations (DASH-26): day and month only, never a year, an age or years of service.
export function CelebrationsCard({ celebrations }: { celebrations: GetMyHomeCelebration[] }) {
  return (
    <SectionCard title="Celebrations" link={{ href: routes.people, label: "People" }}>
      {celebrations.length === 0 ? (
        <EmptyState
          icon={CalendarHeartIcon}
          title="No birthdays or work anniversaries this week."
        />
      ) : (
        <ul className="flex flex-col divide-y">
          {celebrations.map((entry) => (
            <li key={`${entry.employeeId}-${entry.kind}`} className="py-2">
              <UserCell
                person={{
                  displayName: entry.name,
                  pictureUrl: entry.pictureUrl,
                  secondary: celebrationText(entry.kind, entry.month, entry.day),
                }}
                href={routes.person(entry.employeeId)}
              />
            </li>
          ))}
        </ul>
      )}
    </SectionCard>
  );
}
