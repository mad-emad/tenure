import type { CurrentShiftResponse, TodayResponse } from "@/lib/api/generated/model";
import { formatHours, formatTime } from "@/lib/format";
import { clockText, dayStateText, workedMinutesAt } from "./home-model";

// The home designs' sentences about today, as pure functions: the same facts as the check-in
// card (ATT-61, ATT-62) in words, so a design can say the day instead of listing it.

type Shift = Pick<CurrentShiftResponse, "startTime" | "endTime" | "fullDayMinutes"> | null;

function shiftText(shift: Shift, timeZone: string): string {
  return shift === null
    ? ""
    : ` Your shift runs ${formatTime(shift.startTime, timeZone)} to ${formatTime(shift.endTime, timeZone)}.`;
}

/** One or two sentences on where the day stands. */
export function dayLine(today: TodayResponse, shift: Shift, timeZone: string): string {
  const last = today.punches.at(-1);
  const at = last === undefined ? "" : ` at ${formatTime(last.occurredAt, timeZone)}`;
  switch (today.state) {
    case "checkedIn":
      return shift === null
        ? `You checked in${at}.`
        : `You checked in${at}. The shift ends at ${formatTime(shift.endTime, timeZone)}.`;
    case "checkedOut":
      return `You checked out${at}, after ${formatHours(today.workedMinutes)} of work.`;
    case "onLeave":
      return "You are on approved leave today, so there is nothing to record.";
    case "holiday":
      return today.holiday === null
        ? "Today is a holiday. You can still check in if you work."
        : `Today is ${today.holiday.name}. You can still check in if you work.`;
    case "weekend":
      return "Today is not a working day of your shift.";
    case "notScheduled":
      return "No shift is in force for you today. Ask an Admin to assign one.";
    case "notCheckedIn":
    default:
      return `You have not checked in yet.${shiftText(shift, timeZone)}`;
  }
}

/**
 * The day's one figure and the words under it: the time worked once there is any, the clock
 * before the first check-in, and the state alone on a day with nothing to record.
 */
export function dayFigure(
  today: TodayResponse,
  shift: Shift,
  now: Date,
  timeZone: string,
): { figure: string; note: string } {
  const worked = workedMinutesAt(today, now);
  if (today.state === "checkedIn" || today.state === "checkedOut" || worked > 0) {
    const state = dayStateText(today);
    return {
      figure: formatHours(worked),
      note:
        shift === null ? state : `of ${formatHours(shift.fullDayMinutes)}, ${state.toLowerCase()}`,
    };
  }
  if (today.state === "notCheckedIn") {
    return { figure: clockText(now, timeZone), note: "Not checked in" };
  }
  return { figure: dayStateText(today), note: "Nothing to record today" };
}
