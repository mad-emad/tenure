"use client";

import { LogInIcon, LogOutIcon } from "lucide-react";
import { DateText } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { useRecordCheckIn } from "@/lib/api/generated/attendance/attendance";
import type { TodayResponse } from "@/lib/api/generated/model";
import { formatTime } from "@/lib/format";
import { useSession } from "@/lib/session/session-provider";
import { todayText } from "../attendance-display";
import { useInvalidateAttendance } from "../hooks/use-invalidate-attendance";

const notes: Partial<Record<TodayResponse["state"], string>> = {
  onLeave: "You are on approved leave today, so there is nothing to record.",
  holiday: "Today is a holiday. You can still check in if you work.",
  weekend: "Today is not a working day of your shift.",
  notScheduled: "No shift is in force for you today. Ask an Admin to assign one.",
};

// Today's check-in button and punches (ATT-61). The button shows the API's next action, and the
// server's clock records the time (ATT-01), so the page sends only which punch it is.
export function CheckInCard({ today }: { today: TodayResponse }) {
  const { organization } = useSession();
  const invalidate = useInvalidateAttendance();
  const record = useRecordCheckIn({ mutation: { onSuccess: invalidate } });
  const action = today.nextAction;

  async function punch(kind: "checkIn" | "checkOut") {
    try {
      const result = await record.mutateAsync({ data: { kind } });
      const last = result.punches.at(-1);
      const at =
        last === undefined ? "" : ` at ${formatTime(last.occurredAt, organization.timeZone)}`;
      notify.success(kind === "checkIn" ? `Checked in${at}.` : `Checked out${at}.`);
    } catch (error) {
      notify.problem(error);
    }
  }

  return (
    <Card className="flex flex-col gap-4 p-4 md:flex-row md:items-center md:justify-between md:p-6">
      <div className="flex min-w-0 flex-col gap-1">
        <p className="text-sm text-muted-foreground">
          Today, <DateText value={today.workDate} />
        </p>
        <p className="text-xl font-semibold" aria-live="polite">
          {todayText(today, (instant) => formatTime(instant, organization.timeZone))}
        </p>
        {action === "none" && notes[today.state] !== undefined ? (
          <p className="text-sm text-muted-foreground">{notes[today.state]}</p>
        ) : null}
        {today.punches.length > 0 ? (
          <ul
            className="flex flex-wrap gap-x-4 gap-y-1 text-sm text-muted-foreground"
            aria-label="Today's punches"
          >
            {today.punches.map((p) => (
              <li key={p.id}>
                {p.kind === "checkIn" ? "In" : "Out"} <DateText value={p.occurredAt} show="time" />
              </li>
            ))}
          </ul>
        ) : null}
      </div>
      {action === "none" ? null : (
        <Button
          size="lg"
          className="w-full md:w-auto"
          pending={record.isPending}
          onClick={() => void punch(action)}
        >
          {action === "checkIn" ? <LogInIcon aria-hidden /> : <LogOutIcon aria-hidden />}
          {action === "checkIn" ? "Check in" : "Check out"}
        </Button>
      )}
    </Card>
  );
}
