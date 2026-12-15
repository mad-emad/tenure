"use client";

import {
  formatDate,
  formatDateRange,
  formatDateTime,
  formatDays,
  formatHolidayWork,
  formatHours,
  formatMoney,
  formatMonth,
  formatRelative,
  formatShortDate,
  formatTime,
} from "@/lib/format";
import { useSession } from "@/lib/session/session-provider";

// The three formatting components of 10-interface.md UI-34. Each reads the Organization's time
// zone or currency from the session and formats through `lib/format.ts`; no feature formats on
// its own.

/** $4,250.00 in the Organization's currency, aligned digits (UI-11). */
export function Money({ amount }: { amount: number }) {
  const { organization } = useSession();
  return <span className="tabular-nums">{formatMoney(amount, organization.currency)}</span>;
}

export type DateTextProps =
  | { value: string; show?: "date" | "short" | "time" | "dateTime" | "month" }
  | { value: string; show: "range"; end: string }
  /** "3 hours ago"; `now` is the moment to count from (the API's clock in tests and the demo). */
  | { value: string; show: "relative"; now?: Date };

function textFor(props: DateTextProps, timeZone: string): string {
  switch (props.show) {
    case "short":
      return formatShortDate(props.value, timeZone);
    case "month":
      return formatMonth(props.value);
    case "time":
      return formatTime(props.value, timeZone);
    case "dateTime":
      return formatDateTime(props.value, timeZone);
    case "range":
      return formatDateRange(props.value, props.end, timeZone);
    case "relative":
      return formatRelative(props.value, timeZone, props.now ?? new Date());
    case "date":
    case undefined:
    default:
      return formatDate(props.value, timeZone);
  }
}

/**
 * A date, time, range or relative time in a `<time>` element with a machine-readable
 * `dateTime`; a relative time carries the exact date and time as its tooltip (UI-34).
 */
export function DateText(props: DateTextProps) {
  const { organization } = useSession();
  const text = textFor(props, organization.timeZone);
  const exact =
    props.show === "relative" ? formatDateTime(props.value, organization.timeZone) : undefined;
  return (
    <time dateTime={props.value} title={exact} className="tabular-nums">
      {text}
    </time>
  );
}

export type DurationProps =
  /** Hours worked from whole minutes ("7 h 30 min"), or holiday work with its multiplier. */
  | { minutes: number; multiplier?: number }
  /** A day count or balance ("0.5 days"). */
  | { days: number };

/** Hours worked, holiday work, or days, in one component (UI-34). */
export function Duration(props: DurationProps) {
  let text: string;
  if ("days" in props) {
    text = formatDays(props.days);
  } else if (props.multiplier === undefined) {
    text = formatHours(props.minutes);
  } else {
    text = formatHolidayWork(props.minutes, props.multiplier);
  }
  return <span className="tabular-nums">{text}</span>;
}
