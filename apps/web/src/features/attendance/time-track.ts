import type { CurrentShiftResponse, DayResponse, PunchResponse } from "@/lib/api/generated/model";
import { dayReference, punchIntervals } from "./attendance-display";

// A day of My attendance laid on a line of time for the day dialog (UI-58): the shift's hours and
// the sessions as minutes from the start of the work date. It only places what the API sent on a
// scale; every status and every figure still comes from it.

type ShiftWindow = Pick<
  CurrentShiftResponse,
  "name" | "since" | "fullDayMinutes" | "halfDayMinutes" | "startTime" | "endTime"
>;

const dayMinutes = 24 * 60;

/** The least room the time track leaves before its first mark and after its last. */
const air = 30;

/** The minutes from midnight of a time of day ("09:00:00" or "09:00"). */
export function minuteOfDay(time: string): number {
  return Number(time.slice(0, 2)) * 60 + Number(time.slice(3, 5));
}

/** Where a punch falls, in minutes from the start of its work date (past midnight counts on). */
function punchMinute(workDate: string, punch: PunchResponse): number {
  return (punch.localDate > workDate ? dayMinutes : 0) + minuteOfDay(punch.localTime);
}

/**
 * The time of day now in a time zone, in minutes from the start of `workDate`, for the end of a
 * session that is still running.
 */
export function zoneNowMinute(timeZone: string, workDate: string, now: Date = new Date()): number {
  const parts = new Intl.DateTimeFormat("en-CA", {
    timeZone,
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
    hourCycle: "h23",
  }).formatToParts(now);
  const part = (type: Intl.DateTimeFormatPartTypes) =>
    parts.find((entry) => entry.type === type)?.value ?? "00";
  const date = `${part("year")}-${part("month")}-${part("day")}`;
  return (date > workDate ? dayMinutes : 0) + Number(part("hour")) * 60 + Number(part("minute"));
}

export type TrackSegment = {
  key: string;
  from: number;
  /** Null for a check-in that never got its check-out. */
  to: number | null;
};

export type DayTrack = {
  /** The window the track shows, in minutes from the start of the work date. */
  from: number;
  to: number;
  /** The shift's hours, on a day the shift covers. */
  band: { from: number; to: number } | null;
  segments: TrackSegment[];
  /** The whole hours that get a label. */
  ticks: number[];
};

function tickStep(span: number): number {
  if (span <= 8 * 60) {
    return 120;
  }
  return span <= 14 * 60 ? 180 : 360;
}

/**
 * A day as a time track: the shift's window as a band (only on a day the shift covers, as
 * `dayReference` says) and each session as a segment, inside a window of whole hours with at least
 * half an hour of air on both sides. `nowMinute` ends a session still running on the current work date. Null
 * when the day has neither a shift window nor a punch.
 */
export function dayTrack(
  day: Pick<DayResponse, "date" | "status" | "leaveHalf" | "punches">,
  shift: ShiftWindow | null,
  nowMinute: number | null,
): DayTrack | null {
  const band = shift === null || dayReference(day, shift) === null ? null : shiftBand(shift);
  const segments = punchIntervals(day.punches).map(({ start, end }) => {
    const from = punchMinute(day.date, start);
    const close = end === null ? nowMinute : punchMinute(day.date, end);
    return { key: start.id, from, to: close === null || close <= from ? null : close };
  });
  const marks = [
    ...(band === null ? [] : [band.from, band.to]),
    ...segments.flatMap((segment) => [segment.from, segment.to ?? segment.from]),
  ];
  if (marks.length === 0) {
    return null;
  }
  const from = Math.max(0, Math.floor((Math.min(...marks) - air) / 60) * 60);
  const to = Math.ceil((Math.max(...marks) + air) / 60) * 60;
  const step = tickStep(to - from);
  const ticks: number[] = [];
  for (let tick = Math.ceil((from + 1) / step) * step; tick < to; tick += step) {
    ticks.push(tick);
  }
  return { from, to, band, segments, ticks };
}

function shiftBand(shift: ShiftWindow): { from: number; to: number } {
  const from = minuteOfDay(shift.startTime);
  const end = minuteOfDay(shift.endTime);
  return { from, to: end > from ? end : end + dayMinutes };
}

/** "09:00" for a minute of the track; an hour past midnight wraps to the clock's. */
export function clockTime(minute: number): string {
  const wrapped = ((minute % dayMinutes) + dayMinutes) % dayMinutes;
  const hours = String(Math.floor(wrapped / 60)).padStart(2, "0");
  return `${hours}:${String(wrapped % 60).padStart(2, "0")}`;
}
