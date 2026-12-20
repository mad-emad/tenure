"use client";

import { Login2Icon } from "@solar-icons/react/linear/login-2";
import { Logout2Icon } from "@solar-icons/react/linear/logout-2";
import { DateText } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { useRecordCheckIn } from "@/lib/api/generated/attendance/attendance";
import type { TodayResponse } from "@/lib/api/generated/model";
import { formatHours, formatTime } from "@/lib/format";
import { useSession } from "@/lib/session/session-provider";
import { todayText } from "../attendance-display";
import { useInvalidateAttendance } from "../hooks/use-invalidate-attendance";
import { Sessions } from "./sessions";

// The days with nothing to record; on a holiday or a weekend the person may still check in, so
// those carry the button and the worked line instead.
const notes: Partial<Record<TodayResponse["state"], string>> = {
  onLeave: "You are on approved leave today, so there is nothing to record.",
  notScheduled: "No shift is in force for you today. Ask an Admin to assign one.",
};

// Today's check-in (ATT-61): the state as the headline, the time worked under it, the next
// action as the one button, and the day's punches as sessions, check-in to check-out, each with
// its length. The button shows the API's next action, and the server's clock records the time
// (ATT-01), so the page sends only which punch it is.
export function CheckInCard({ today }: { today: TodayResponse }) {
  const { organization } = useSession();
  const invalidate = useInvalidateAttendance();
  const record = useRecordCheckIn({ mutation: { onSuccess: invalidate } });
  const action = today.nextAction;
  const time = (instant: string) => formatTime(instant, organization.timeZone);

  async function punch(kind: "checkIn" | "checkOut") {
    try {
      const result = await record.mutateAsync({ data: { kind } });
      const last = result.punches.at(-1);
      const at = last === undefined ? "" : ` at ${time(last.occurredAt)}`;
      notify.success(kind === "checkIn" ? `Checked in${at}.` : `Checked out${at}.`);
    } catch (error) {
      notify.problem(error);
    }
  }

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
        {action === "none" ? null : (
          // One width for both actions, so the button is the same box after a press.
          <Button
            className="w-full md:w-32"
            pending={record.isPending}
            onClick={() => void punch(action)}
          >
            {action === "checkIn" ? <Login2Icon aria-hidden /> : <Logout2Icon aria-hidden />}
            {action === "checkIn" ? "Check in" : "Check out"}
          </Button>
        )}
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

// Beside a button this line is always there, before the first check-in too: the button is placed
// by the text's height, so a line that came with the press would move it.
function Detail({ today, time }: { today: TodayResponse; time: (instant: string) => string }) {
  if (today.nextAction !== "none" || today.state === "checkedIn" || today.state === "checkedOut") {
    const open = today.state === "checkedIn" ? today.punches.at(-1) : undefined;
    return (
      <p className="text-sm text-muted-foreground">
        {formatHours(today.workedMinutes)} worked today
        {open === undefined ? null : ` · since ${time(open.occurredAt)}`}
      </p>
    );
  }
  const note = notes[today.state];
  return note === undefined ? null : <p className="text-sm text-muted-foreground">{note}</p>;
}
