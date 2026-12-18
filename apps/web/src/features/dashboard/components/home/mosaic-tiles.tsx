"use client";

import { ChatRoundIcon } from "@solar-icons/react/linear/chat-round";
import { HeartIcon } from "@solar-icons/react/linear/heart";
import Link from "next/link";
import type { ReactNode } from "react";
import { Avatar } from "@/components/shared/avatar";
import { DateText } from "@/components/shared/format";
import { focusRing, linkClasses } from "@/components/ui/focus";
import type { DayResponse, ListAnnouncementsItem } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";
import { workedMinutesAt } from "../../home-model";
import { dayFigure, dayLine } from "../../home-words";
import type { HomeData } from "./home-data";
import { announcementText } from "./home-rows";

// The two large tiles of the Mosaic design: today, as a ring that fills with the day's hours, and
// the newest announcement set as a post.

const ring = { size: 132, stroke: 12 };
const ringRadius = (ring.size - ring.stroke) / 2;
const ringLength = 2 * Math.PI * ringRadius;

/** The share of the shift's full day worked so far, 0 to 1; null on a day with no shift. */
function dayShare(data: HomeData): number | null {
  const full = data.attendance.shift?.fullDayMinutes ?? 0;
  return full === 0 ? null : Math.min(1, workedMinutesAt(data.today, data.now) / full);
}

// Today is the one inverted tile: the page's text colour as its surface, so it leads the grid.
export function TodayTile({ data, action }: { data: HomeData; action: ReactNode }) {
  const share = dayShare(data);
  const shift = data.attendance.shift;
  const { figure, note } = dayFigure(data.today, shift, data.now, data.timeZone);
  return (
    <section
      aria-label="Today"
      className="col-span-2 flex flex-col justify-between gap-6 rounded-xl bg-foreground p-5 text-background md:row-span-2 md:p-6"
    >
      <div className="flex items-center gap-5">
        <span className="relative shrink-0">
          <svg
            aria-hidden
            width={ring.size}
            height={ring.size}
            viewBox={`0 0 ${String(ring.size)} ${String(ring.size)}`}
            className="-rotate-90"
          >
            <circle
              cx={ring.size / 2}
              cy={ring.size / 2}
              r={ringRadius}
              fill="none"
              strokeWidth={ring.stroke}
              className="stroke-background/15"
            />
            <circle
              cx={ring.size / 2}
              cy={ring.size / 2}
              r={ringRadius}
              fill="none"
              strokeWidth={ring.stroke}
              strokeLinecap="round"
              strokeDasharray={ringLength}
              strokeDashoffset={ringLength * (1 - (share ?? 0))}
              className="stroke-tag-emerald transition-[stroke-dashoffset] duration-700 ease-out"
            />
          </svg>
          <span className="absolute inset-0 flex items-center justify-center text-2xl font-semibold tabular-nums">
            {share === null ? "–" : `${String(Math.round(share * 100))}%`}
          </span>
        </span>
        <div className="flex min-w-0 flex-col gap-1">
          <p className="text-sm text-background/70">Today</p>
          <p className="text-3xl font-semibold tracking-tight tabular-nums" aria-live="polite">
            {figure}
          </p>
          <p className="text-sm text-background/70">{note}</p>
        </div>
      </div>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <p className="max-w-xs min-w-0 flex-1 text-sm text-pretty text-background/70">
          {dayLine(data.today, shift, data.timeZone)}
        </p>
        {action}
      </div>
    </section>
  );
}

const dayTones: Partial<Record<DayResponse["status"], string>> = {
  present: "bg-tag-blue",
  halfDay: "bg-tag-blue/60",
  absent: "bg-danger-foreground",
  incomplete: "bg-warning-foreground",
  leave: "bg-tag-violet",
  halfDayLeave: "bg-tag-violet/60",
};

/** The last two weeks as one mark a day: worked, away, missed, or a day off. */
export function DayMarks({ days }: { days: DayResponse[] }) {
  const recent = days.toSorted((a, b) => a.date.localeCompare(b.date)).slice(-14);
  return (
    <span aria-hidden className="flex gap-1">
      {recent.map((day) => (
        <span
          key={day.date}
          className={cn("h-6 flex-1 rounded-xs", dayTones[day.status] ?? "bg-tag-blue/20")}
        />
      ))}
    </span>
  );
}

// The newest announcement as a post: who said it, the title, the start of the text and how it
// was received; the two before it as one line each (DASH-23).
export function NewsTile({ items }: { items: ListAnnouncementsItem[] }) {
  const [lead, ...rest] = items;
  return (
    <section
      aria-label="Announcements"
      className="col-span-2 flex flex-col gap-4 rounded-xl bg-card p-5 md:row-span-2 md:p-6 xl:col-span-3"
    >
      {lead === undefined ? (
        <p className="text-sm text-muted-foreground">No announcements yet.</p>
      ) : (
        <>
          <div className="flex items-center gap-3">
            <Avatar
              name={lead.authorName}
              pictureUrl={lead.authorPictureUrl}
              size={40}
              decorative
            />
            <p className="flex min-w-0 flex-col text-sm">
              <span className="truncate font-medium">{lead.authorName}</span>
              <span className="truncate text-xs text-muted-foreground">
                <DateText value={lead.createdAt} show="relative" />
              </span>
            </p>
          </div>
          <Link
            href={routes.announcement(lead.id)}
            className={cn("flex flex-col gap-2 rounded-md", focusRing)}
          >
            <span className="text-lg leading-snug font-semibold text-balance">{lead.title}</span>
            <span className="line-clamp-3 text-sm text-pretty text-muted-foreground">
              {announcementText(lead)}
            </span>
          </Link>
          <p className="flex items-center gap-4 text-sm text-muted-foreground tabular-nums">
            <span className="flex items-center gap-1.5">
              <HeartIcon aria-hidden className="size-4" />
              {lead.likeCount}
              <span className="sr-only">likes</span>
            </span>
            <span className="flex items-center gap-1.5">
              <ChatRoundIcon aria-hidden className="size-4" />
              {lead.commentCount}
              <span className="sr-only">comments</span>
            </span>
          </p>
        </>
      )}
      {rest.length === 0 ? null : (
        <ul className="mt-auto flex flex-col divide-y border-t">
          {rest.map((item) => (
            <li key={item.id} className="flex items-baseline justify-between gap-4 py-2.5 text-sm">
              <Link href={routes.announcement(item.id)} className={cn(linkClasses, "truncate")}>
                {item.title}
              </Link>
              <span className="shrink-0 text-xs text-muted-foreground">
                <DateText value={item.createdAt} show="relative" />
              </span>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
