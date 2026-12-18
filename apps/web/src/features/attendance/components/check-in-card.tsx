"use client";

import { DateText } from "@/components/shared/format";
import { Card } from "@/components/ui/card";
import type { TodayResponse } from "@/lib/api/generated/model";
import { formatHours, formatTime } from "@/lib/format";
import { useSession } from "@/lib/session/session-provider";
import { todayText } from "../attendance-display";
import { CheckInButton } from "./check-in-button";
import { Sessions } from "./sessions";

const notes: Partial<Record<TodayResponse["state"], string>> = {
  onLeave: "You are on approved leave today, so there is nothing to record.",
  holiday: "Today is a holiday. You can still check in if you work.",
  weekend: "Today is not a working day of your shift.",
  notScheduled: "No shift is in force for you today. Ask an Admin to assign one.",
};

// Today's check-in (ATT-61): the state as the headline, the time worked under it, the next
// action as the one button, and the day's punches as sessions, check-in to check-out, each with
// its length.
export function CheckInCard({ today }: { today: TodayResponse }) {
  const { organization } = useSession();
  const time = (instant: string) => formatTime(instant, organization.timeZone);

  return (
    <Card>
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div className="flex min-w-0 flex-col gap-1">
          <p className="text-sm text-muted-foreground">
            Today, <DateText value={today.workDate} />
          </p>
          <p className="flex items-center gap-2 text-2xl font-semibold" aria-live="polite">
            {today.state === "checkedIn" ? (
              <span aria-hidden className="size-2 shrink-0 rounded-full bg-success-foreground" />
            ) : null}
            {headline(today)}
          </p>
          <Detail today={today} time={time} />
        </div>
        <CheckInButton today={today} className="w-full md:w-auto" />
      </div>
      {today.punches.length === 0 ? null : (
        <Sessions punches={today.punches} label="Today's sessions" live />
      )}
    </Card>
  );
}

// "Checked in" and "Checked out" stand alone; the time worked goes on the line under them.
function headline(today: TodayResponse): string {
  if (today.state === "checkedIn") {
    return "Checked in";
  }
  if (today.state === "checkedOut") {
    return "Checked out";
  }
  return todayText(today, () => "");
}

function Detail({ today, time }: { today: TodayResponse; time: (instant: string) => string }) {
  if (today.state === "checkedIn" || today.state === "checkedOut") {
    const open = today.state === "checkedIn" ? today.punches.at(-1) : undefined;
    return (
      <p className="text-sm text-muted-foreground">
        {formatHours(today.workedMinutes)} worked today
        {open === undefined ? null : ` · since ${time(open.occurredAt)}`}
      </p>
    );
  }
  const note = today.nextAction === "none" ? notes[today.state] : undefined;
  return note === undefined ? null : <p className="text-sm text-muted-foreground">{note}</p>;
}
