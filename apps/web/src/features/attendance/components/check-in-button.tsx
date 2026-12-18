"use client";

import { Login2Icon } from "@solar-icons/react/linear/login-2";
import { Logout2Icon } from "@solar-icons/react/linear/logout-2";
import { notify } from "@/components/shared/notify";
import { Button, type ButtonProps } from "@/components/ui/button";
import { useRecordCheckIn } from "@/lib/api/generated/attendance/attendance";
import type { TodayResponse } from "@/lib/api/generated/model";
import { formatTime } from "@/lib/format";
import { useSession } from "@/lib/session/session-provider";
import { useInvalidateAttendance } from "../hooks/use-invalidate-attendance";

/**
 * The day's one action (ATT-61): the button shows the API's next action, check in or check out,
 * and nothing when there is none. The server's clock records the time (ATT-01), so the page
 * sends only which punch it is. The check-in card and every home design use this one button.
 */
export function CheckInButton({
  today,
  variant,
  className,
}: {
  today: TodayResponse;
  variant?: ButtonProps["variant"];
  className?: string;
}) {
  const { organization } = useSession();
  const invalidate = useInvalidateAttendance();
  const record = useRecordCheckIn({ mutation: { onSuccess: invalidate } });
  const action = today.nextAction;
  if (action === "none") {
    return null;
  }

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
    <Button
      variant={variant}
      className={className}
      pending={record.isPending}
      onClick={() => void punch(action)}
    >
      {action === "checkIn" ? <Login2Icon aria-hidden /> : <Logout2Icon aria-hidden />}
      {action === "checkIn" ? "Check in" : "Check out"}
    </Button>
  );
}
