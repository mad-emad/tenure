// The values the date fields hold, as the API writes them (API-62): calendar dates are
// `YYYY-MM-DD`, times `HH:mm`, and a local date and time `YYYY-MM-DDTHH:mm`. The calendar works
// with local `Date` objects, so these helpers convert at the edge without any time zone shift.

const isoDate = /^(\d{4})-(\d{2})-(\d{2})$/;

const pad = (value: number) => String(value).padStart(2, "0");

/** A local calendar day as `YYYY-MM-DD`. */
export function toIsoDate(date: Date): string {
  return `${String(date.getFullYear())}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/** `YYYY-MM-DD` as a local `Date` at midnight, or undefined when it is not a real date. */
export function fromIsoDate(value: string | null | undefined): Date | undefined {
  const match = isoDate.exec(value ?? "");
  if (match === null) {
    return undefined;
  }
  const [year, month, day] = [Number(match[1]), Number(match[2]), Number(match[3])];
  const date = new Date(year, month - 1, day);
  return date.getMonth() === month - 1 && date.getDate() === day ? date : undefined;
}

export type DateRangeValue = { start: string; end: string };

/** Splits `YYYY-MM-DDTHH:mm` into its date and time; either part may be missing. */
export function splitDateTime(value: string | null | undefined): { date: string; time: string } {
  const [date = "", time = ""] = (value ?? "").split("T");
  return { date, time: time.slice(0, 5) };
}

/** Joins a date and a time into `YYYY-MM-DDTHH:mm`; null until the date is chosen. */
export function joinDateTime(date: string, time: string): string | null {
  if (date === "") {
    return null;
  }
  return `${date}T${time === "" ? "00:00" : time}`;
}
