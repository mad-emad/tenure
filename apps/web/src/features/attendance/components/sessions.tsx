"use client";

import { ArrowRightIcon } from "@solar-icons/react/linear/arrow-right";
import { useState } from "react";
import { DateText } from "@/components/shared/format";
import { MoreButton } from "@/components/shared/section-card";
import type { PunchResponse } from "@/lib/api/generated/model";
import { formatHours } from "@/lib/format";
import { cn } from "@/lib/utils";
import { intervalMinutes, punchIntervals } from "../attendance-display";

// The latest sessions show; earlier ones open on request, so a day of many punches stays short.
const shown = 3;

// A day's punches as sessions on a panel of the page's colour inside the card: one row each, start
// to end and its length (ATT-61). On the day still in progress a session without its check-out
// ends in "Now"; on an earlier day it says "No check-out". The check-in card and the day dialog
// both use it.
export function Sessions({
  punches,
  label,
  live,
  on = "card",
}: {
  punches: PunchResponse[];
  /** The list's accessible name: "Today's sessions". */
  label: string;
  /** The day is the current work date, so an open session is still running. */
  live: boolean;
  /** What it sits on: inside a card the panel is the page's colour, in a dialog the card's. */
  on?: "card" | "dialog";
}) {
  const [all, setAll] = useState(false);
  const sessions = punchIntervals(punches);
  const hidden = all ? 0 : Math.max(0, sessions.length - shown);
  return (
    <div
      className={cn("flex flex-col rounded-lg px-4", on === "card" ? "bg-background" : "bg-card")}
    >
      {hidden === 0 ? null : (
        <span className="pt-3">
          <MoreButton onClick={() => setAll(true)}>
            Show {hidden} earlier {hidden === 1 ? "session" : "sessions"}
          </MoreButton>
        </span>
      )}
      <ul aria-label={label} className="flex flex-col divide-y">
        {sessions.slice(hidden).map(({ start, end }, index, list) => (
          <li
            key={start.id}
            className="flex items-center justify-between gap-4 py-3 text-sm tabular-nums"
          >
            <span className="flex items-center gap-2">
              <DateText value={start.occurredAt} show="time" />
              <ArrowRightIcon aria-hidden className="size-4 text-muted-foreground rtl:rotate-180" />
              <span className="sr-only">to</span>
              {end === null ? (
                <span className="text-muted-foreground">
                  {live && index === list.length - 1 ? "Now" : "No check-out"}
                </span>
              ) : (
                <DateText value={end.occurredAt} show="time" />
              )}
            </span>
            <span className="text-muted-foreground">
              {end === null ? null : formatHours(intervalMinutes(start, end))}
            </span>
          </li>
        ))}
      </ul>
    </div>
  );
}
