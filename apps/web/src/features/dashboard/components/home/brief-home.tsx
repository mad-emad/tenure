"use client";

import type { Route } from "next";
import Link from "next/link";
import { Fragment, type ReactNode } from "react";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { focusRing } from "@/components/ui/focus";
import { formatCount, formatDays, formatShortDate } from "@/lib/format";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";
import { longDate, requestHref } from "../../dashboard-display";
import { nextHoliday, occasions, whenText } from "../../home-model";
import { dayLine } from "../../home-words";
import type { HomeData, HomeDesignProps } from "./home-data";
import { announcementText } from "./home-rows";

// Design 3, "Brief": the home written out, the way a good assistant would say it. No cards and
// no figures on tiles: one column of large serif sentences made from the same facts, with the
// facts in ink and the words around them in grey, and every fact a link to where it lives.
export function BriefHome({ data, checkIn: CheckIn }: HomeDesignProps) {
  return (
    <Page>
      <article className="mx-auto flex w-full max-w-3xl flex-col gap-10 py-2 md:gap-12 md:py-8">
        <header className="flex flex-col gap-4">
          <p className="text-sm text-muted-foreground">{longDate(data.home.today)}</p>
          <h1 className="font-serif text-5xl leading-none tracking-tight text-balance sm:text-6xl md:text-7xl">
            {data.greeting}, {data.first}.
          </h1>
        </header>
        <Passage label="Today">
          <Lines>{dayLine(data.today, data.attendance.shift, data.timeZone)}</Lines>
          <CheckIn today={data.today} className="mt-1 min-w-36 self-start" />
        </Passage>
        <Passage label="Waiting">
          <Lines>
            <ForYou data={data} /> <Mine data={data} />
          </Lines>
        </Passage>
        <Passage label="Time off">
          <Lines>
            <TimeOff data={data} />
          </Lines>
        </Passage>
        <Passage label="Ahead">
          <Lines>
            <Ahead data={data} />
          </Lines>
        </Passage>
        <News data={data} />
        <nav
          aria-label="Shortcuts"
          className="flex flex-wrap gap-x-6 gap-y-2 border-t pt-6 text-sm"
        >
          <A href={routes.leave}>Request leave</A>
          <A href={routes.expenseNew}>Add an expense</A>
          <A href={routes.pay}>My pay</A>
          <A href={routes.attendance}>My attendance</A>
        </nav>
      </article>
    </Page>
  );
}

// A passage of the brief: its subject in the margin on wide screens, above it on phones.
function Passage({ label, children }: { label: string; children: ReactNode }) {
  return (
    <section className="grid gap-x-8 gap-y-2 md:grid-cols-[6rem_minmax(0,1fr)]">
      <h2 className="text-sm text-muted-foreground md:pt-2.5">{label}</h2>
      <div className="flex min-w-0 flex-col gap-4">{children}</div>
    </section>
  );
}

function Lines({ children }: { children: ReactNode }) {
  return (
    <p className="font-serif text-2xl leading-snug text-pretty text-muted-foreground md:text-3xl md:leading-snug">
      {children}
    </p>
  );
}

/** A fact inside a sentence: in ink, and a link when it has a place. */
function A({ href, children }: { href: Route; children: ReactNode }) {
  return (
    <Link
      href={href}
      className={cn(
        "rounded-xs text-foreground underline decoration-border decoration-1 underline-offset-4 transition-colors duration-150 ease-out hover:decoration-foreground",
        focusRing,
      )}
    >
      {children}
    </Link>
  );
}

function Ink({ children }: { children: ReactNode }) {
  return <span className="text-foreground">{children}</span>;
}

/** "a", "a and b", "a, b and c". */
function Joined({ items }: { items: { key: string; node: ReactNode }[] }) {
  return items.map((item, index) => (
    <Fragment key={item.key}>
      {index === 0 ? "" : index === items.length - 1 ? " and " : ", "}
      {item.node}
    </Fragment>
  ));
}

// What waits for the person's decision (DASH-25); nothing is said to someone who decides nothing.
function ForYou({ data: { home } }: { data: HomeData }) {
  const parts: { key: string; node: ReactNode }[] = [];
  if (home.waitingForYou !== null && home.waitingForYou > 0) {
    parts.push({
      key: "team",
      node: (
        <A href={routes.team.approvals}>
          {formatCount(home.waitingForYou, "request", "requests")} from your team
        </A>
      ),
    });
  }
  if (home.feedbackRequests > 0) {
    parts.push({
      key: "feedback",
      node: (
        <A href={routes.feedbackRequests}>
          {formatCount(home.feedbackRequests, "feedback request", "feedback requests")}
        </A>
      ),
    });
  }
  if (parts.length === 0) {
    return home.waitingForYou === null ? null : "Nothing waits for your decision.";
  }
  const many = parts.length > 1 || (home.waitingForYou ?? home.feedbackRequests) > 1;
  return (
    <>
      <Joined items={parts} /> {many ? "wait" : "waits"} for you.
    </>
  );
}

// The person's own waiting requests (DASH-22): the newest by name, the rest as a count.
function Mine({ data: { home } }: { data: HomeData }) {
  if (home.myRequests.length === 0) {
    return "None of your own requests are waiting.";
  }
  const shown = home.myRequests.slice(0, 3);
  const more = home.myRequestsTotal - shown.length;
  return (
    <>
      Of your own, <Ink>{formatCount(home.myRequestsTotal, "request is", "requests are")}</Ink>{" "}
      still waiting:{" "}
      <Joined
        items={shown.map((request) => ({
          key: request.id,
          node: <A href={requestHref(request.kind, request.id)}>{request.title}</A>,
        }))}
      />
      {more > 0 ? `, and ${String(more)} more` : ""}.
    </>
  );
}

function TimeOff({ data: { balances } }: { data: HomeData }) {
  if (balances.length === 0) {
    return "No leave policy applies to you yet.";
  }
  return (
    <>
      You can book{" "}
      <Joined
        items={balances.map((row) => ({
          key: row.id,
          node: (
            <>
              <Ink>{formatDays(row.available)}</Ink> of {row.name}
            </>
          ),
        }))}
      />
      . <A href={routes.leave}>Request leave</A> when you need it.
    </>
  );
}

// The next holiday (DASH-24) and the people celebrating around today (DASH-26).
function Ahead({ data }: { data: HomeData }) {
  const holiday = nextHoliday(data.holidays, data.home.today);
  const people = occasions(data.home.today, [], data.home.celebrations);
  if (holiday === null && people.length === 0) {
    return "No holidays or celebrations are close.";
  }
  return (
    <>
      {holiday === null ? null : (
        <>
          The next holiday is <Ink>{holiday.name}</Ink>, {whenText(holiday.days)}
          {holiday.days > 1 ? ` on ${formatShortDate(holiday.date, data.timeZone)}` : ""}.{" "}
        </>
      )}
      {people.slice(0, 4).map((entry) => (
        <Fragment key={entry.key}>
          <A href={routes.person(entry.person?.employeeId ?? "")}>{entry.title}</A>
          {entry.kind === "birthday" ? " has a birthday" : " marks a work anniversary"}
          {entry.days < 0 ? ", " : " "}
          {whenText(entry.days)}.{" "}
        </Fragment>
      ))}
      {people.length > 4
        ? `${formatCount(people.length - 4, "more celebration is", "more celebrations are")} close.`
        : null}
    </>
  );
}

// The newest announcement as a quotation, and the two before it as one sentence (DASH-23).
function News({ data: { announcements } }: { data: HomeData }) {
  const [lead, ...rest] = announcements;
  return (
    <Passage label="News">
      {lead === undefined ? (
        <Lines>No announcements yet.</Lines>
      ) : (
        <figure className="flex flex-col gap-3 border-s-2 border-foreground ps-5">
          <blockquote className="flex flex-col gap-2">
            <Link
              href={routes.announcement(lead.id)}
              className={cn(
                "rounded-xs font-serif text-2xl leading-snug text-balance hover:underline md:text-3xl md:leading-snug",
                focusRing,
              )}
            >
              {lead.title}
            </Link>
            <p className="line-clamp-4 text-base text-pretty text-muted-foreground">
              {announcementText(lead)}
            </p>
          </blockquote>
          <figcaption className="text-sm text-muted-foreground">
            {lead.authorName}, {lead.authorJobTitle},{" "}
            <DateText value={lead.createdAt} show="relative" />
          </figcaption>
        </figure>
      )}
      {rest.length === 0 ? null : (
        <p className="text-base text-pretty text-muted-foreground">
          Before that:{" "}
          <Joined
            items={rest.map((item) => ({
              key: item.id,
              node: <A href={routes.announcement(item.id)}>{item.title}</A>,
            }))}
          />
          . <A href={routes.announcements}>All announcements</A>
        </p>
      )}
    </Passage>
  );
}
