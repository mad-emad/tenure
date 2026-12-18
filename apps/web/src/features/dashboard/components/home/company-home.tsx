"use client";

import { ChatRoundIcon } from "@solar-icons/react/linear/chat-round";
import { HeartIcon } from "@solar-icons/react/linear/heart";
import Link from "next/link";
import type { ReactNode } from "react";
import { Avatar } from "@/components/shared/avatar";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { MoreLink } from "@/components/shared/section-card";
import { focusRing } from "@/components/ui/focus";
import type { ListAnnouncementsItem } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";
import { type Occasion, occasions, whenText } from "../../home-model";
import { dayFigure } from "../../home-words";
import type { HomeData, HomeDesignProps } from "./home-data";
import {
  BalanceBars,
  CountLink,
  DateLeaf,
  OccasionIcon,
  RequestRows,
  announcementText,
} from "./home-rows";

// Design 5, "Company": the home opens on the people and the news, the way a company's own feed
// would, and keeps the person's own day in a panel at the side. On a phone the day comes first
// in one compact card, then the people, then the posts.
export function CompanyHome({ data, checkIn: CheckIn }: HomeDesignProps) {
  const around = occasions(data.home.today, data.holidays, data.home.celebrations);
  return (
    <Page>
      <div className="flex flex-col gap-6 lg:grid lg:grid-cols-[minmax(0,1fr)_21rem] lg:items-start lg:gap-8">
        <div className="contents lg:flex lg:min-w-0 lg:flex-col lg:gap-6">
          <Around items={around} />
          <Feed items={data.announcements} />
        </div>
        <aside className="contents lg:sticky lg:top-6 lg:flex lg:flex-col lg:gap-4">
          <Me data={data} action={<CheckIn today={data.today} className="w-full" />} />
          <Mine data={data} />
        </aside>
      </div>
    </Page>
  );
}

const rings: Record<Occasion["kind"], string> = {
  birthday: "ring-tag-pink",
  workAnniversary: "ring-tag-violet",
  holiday: "ring-tag-emerald",
};

// Who and what is around today, as a row of circles: a person for a birthday or a work
// anniversary (DASH-26), a date for a holiday (DASH-24). The ring's colour says which.
function Around({ items }: { items: Occasion[] }) {
  if (items.length === 0) {
    return null;
  }
  return (
    <section
      aria-label="Around you"
      className="order-2 -mx-4 [scrollbar-width:none] overflow-x-auto px-4 sm:mx-0 sm:px-0"
    >
      <ul className="flex gap-4 py-1 sm:gap-5">
        {items.map((entry) => (
          <li key={entry.key} className="w-20 shrink-0">
            <Bubble entry={entry} />
          </li>
        ))}
      </ul>
    </section>
  );
}

function Bubble({ entry }: { entry: Occasion }) {
  const face = (
    <span
      className={cn(
        "relative flex rounded-full p-0.5 ring-2 ring-offset-2 ring-offset-background",
        rings[entry.kind],
        entry.days < 0 && "opacity-60",
      )}
    >
      {entry.person === null ? (
        <DateLeaf date={entry.date} className="size-16 rounded-full bg-card" />
      ) : (
        <>
          <Avatar name={entry.title} pictureUrl={entry.person.pictureUrl} size={64} decorative />
          <span className="absolute -end-1 -bottom-1 flex size-6 items-center justify-center rounded-full bg-background">
            <OccasionIcon kind={entry.kind} className="size-4" />
          </span>
        </>
      )}
    </span>
  );
  const words = (
    <>
      <span className="w-full truncate text-xs font-medium">
        {entry.person === null ? entry.title : entry.title.split(" ")[0]}
      </span>
      <span className="w-full truncate text-[0.6875rem] text-muted-foreground">
        {whenText(entry.days)}
      </span>
    </>
  );
  const frame = "flex flex-col items-center gap-1.5 text-center";
  return entry.person === null ? (
    <span className={frame}>
      {face}
      {words}
    </span>
  ) : (
    <Link
      href={routes.person(entry.person.employeeId)}
      aria-label={`${entry.title}, ${entry.kind === "birthday" ? "birthday" : "work anniversary"} ${whenText(entry.days)}`}
      className={cn(frame, "rounded-lg", focusRing)}
    >
      {face}
      {words}
    </Link>
  );
}

// The newest announcements as posts (DASH-23): who wrote it, the title, the start of the text
// and how it was received.
function Feed({ items }: { items: ListAnnouncementsItem[] }) {
  return (
    <section aria-label="Announcements" className="order-3 flex flex-col gap-4">
      {items.length === 0 ? (
        <p className="rounded-xl bg-card p-6 text-sm text-muted-foreground">
          No announcements yet.
        </p>
      ) : (
        items.map((item) => <Post key={item.id} item={item} />)
      )}
      <MoreLink href={routes.announcements} label="All announcements" />
    </section>
  );
}

function Post({ item }: { item: ListAnnouncementsItem }) {
  return (
    <article className="flex flex-col gap-4 rounded-xl bg-card p-5 md:p-6">
      <div className="flex items-center gap-3">
        <Avatar name={item.authorName} pictureUrl={item.authorPictureUrl} size={40} decorative />
        <p className="flex min-w-0 flex-1 flex-col text-sm">
          <span className="truncate font-medium">{item.authorName}</span>
          <span className="truncate text-xs text-muted-foreground">{item.authorJobTitle}</span>
        </p>
        <span className="shrink-0 text-xs text-muted-foreground">
          <DateText value={item.createdAt} show="relative" />
        </span>
      </div>
      <Link
        href={routes.announcement(item.id)}
        className={cn("flex flex-col gap-2 rounded-md", focusRing)}
      >
        <h2 className="text-xl leading-snug font-semibold text-balance">{item.title}</h2>
        <span className="line-clamp-4 text-sm text-pretty whitespace-pre-line text-muted-foreground">
          {announcementText(item)}
        </span>
      </Link>
      <p className="flex items-center gap-5 border-t pt-3 text-sm text-muted-foreground tabular-nums">
        <span className="flex items-center gap-1.5">
          <HeartIcon aria-hidden className="size-5" />
          {item.likeCount}
          <span className="sr-only">likes</span>
        </span>
        <span className="flex items-center gap-1.5">
          <ChatRoundIcon aria-hidden className="size-5" />
          {item.commentCount}
          <span className="sr-only">comments</span>
        </span>
      </p>
    </article>
  );
}

// The person's own day: who they are, where today stands, the check-in, and what waits for
// their decision (DASH-20, DASH-25).
function Me({ data, action }: { data: HomeData; action: ReactNode }) {
  const { figure, note } = dayFigure(data.today, data.attendance.shift, data.now, data.timeZone);
  const { home } = data;
  return (
    <section className="order-1 flex flex-col gap-4 rounded-xl bg-card p-5">
      <div className="flex items-center gap-3">
        <Avatar name={data.name} pictureUrl={data.pictureUrl} size={40} decorative />
        <h1 className="min-w-0 flex-1 text-lg leading-tight font-semibold text-balance">
          {data.greeting}, {data.first}
        </h1>
      </div>
      <div className="flex items-end justify-between gap-4">
        <p className="text-3xl font-semibold tracking-tight tabular-nums" aria-live="polite">
          {figure}
        </p>
        <p className="pb-1 text-end text-sm text-muted-foreground">{note}</p>
      </div>
      {action}
      {home.waitingForYou === null && home.feedbackRequests === 0 ? null : (
        <div className="flex flex-col gap-3 border-t pt-4">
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
        </div>
      )}
    </section>
  );
}

// The rest of what is the person's own: their waiting requests (DASH-22) and the leave they can
// book (DASH-21).
function Mine({ data: { home, balances } }: { data: HomeData }) {
  return (
    <section className="order-4 flex flex-col gap-5 rounded-xl bg-card p-5">
      <div className="flex flex-col gap-3">
        <h2 className="text-sm font-semibold">Your requests</h2>
        {home.myRequests.length === 0 ? (
          <p className="text-sm text-muted-foreground">None of your requests are waiting.</p>
        ) : (
          <RequestRows requests={home.myRequests} />
        )}
        {home.myRequestsTotal > home.myRequests.length ? (
          <p className="text-sm text-muted-foreground">
            {home.myRequestsTotal} of your requests are waiting in all.
          </p>
        ) : null}
      </div>
      {balances.length === 0 ? null : (
        <div className="flex flex-col gap-4 border-t pt-4">
          <h2 className="text-sm font-semibold">Leave you can book</h2>
          <BalanceBars rows={balances} />
          <MoreLink href={routes.leave} label="Request leave" />
        </div>
      )}
    </section>
  );
}
