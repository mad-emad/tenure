// The one formatting module (10-interface.md UI-34, 05-architecture.md WEB-43): `en-US`, the
// Organization's time zone and currency. Calendar dates (`YYYY-MM-DD`) are wall dates and are
// never shifted by a time zone; instants are shown in the Organization's zone.
const locale = "en-US";

/** A calendar date or an instant as a Date; calendar dates are pinned to UTC midnight. */
function toDate(value: string): Date {
  return /^\d{4}-\d{2}-\d{2}$/.test(value) ? new Date(`${value}T00:00:00Z`) : new Date(value);
}

function zoneFor(value: string, timeZone: string): string {
  return /^\d{4}-\d{2}-\d{2}$/.test(value) ? "UTC" : timeZone;
}

/** Sep 30, 2026 */
export function formatDate(value: string, timeZone: string): string {
  return new Intl.DateTimeFormat(locale, {
    dateStyle: "medium",
    timeZone: zoneFor(value, timeZone),
  }).format(toDate(value));
}

/** Dec 12: a date without its year, for chart axes and short lists. */
export function formatShortDate(value: string, timeZone: string): string {
  return new Intl.DateTimeFormat(locale, {
    month: "short",
    day: "numeric",
    timeZone: zoneFor(value, timeZone),
  }).format(toDate(value));
}

/** Jan 3: a day and month with no year at all, such as a birthday (DASH-26). */
export function formatDayMonth(month: number, day: number): string {
  return new Intl.DateTimeFormat(locale, {
    month: "short",
    day: "numeric",
    timeZone: "UTC",
  }).format(new Date(Date.UTC(2000, month - 1, day)));
}

/** Jun 2027 from a machine-readable year and month (YYYY-MM). */
export function formatMonth(value: string): string {
  return new Intl.DateTimeFormat(locale, {
    month: "short",
    year: "numeric",
    timeZone: "UTC",
  }).format(toDate(value + "-01"));
}

/** Sep 28 – Oct 2, 2026: both ends, shortened when they share month or year. */
export function formatDateRange(start: string, end: string, timeZone: string): string {
  const format = new Intl.DateTimeFormat(locale, {
    dateStyle: "medium",
    timeZone: zoneFor(start, timeZone),
  });
  return format.formatRange(toDate(start), toDate(end));
}

/** 9:05 AM, from an instant or a time of day (`HH:mm:ss`). */
export function formatTime(value: string, timeZone: string): string {
  if (/^\d{2}:\d{2}(:\d{2})?$/.test(value)) {
    return new Intl.DateTimeFormat(locale, { timeStyle: "short", timeZone: "UTC" }).format(
      new Date(`1970-01-01T${value.length === 5 ? `${value}:00` : value}Z`),
    );
  }
  return new Intl.DateTimeFormat(locale, { timeStyle: "short", timeZone }).format(new Date(value));
}

/** Sep 30, 2026, 9:05 AM */
export function formatDateTime(value: string, timeZone: string): string {
  return new Intl.DateTimeFormat(locale, {
    dateStyle: "medium",
    timeStyle: "short",
    timeZone,
  }).format(new Date(value));
}

const units: [Intl.RelativeTimeFormatUnit, number][] = [
  ["hour", 3_600],
  ["minute", 60],
  ["second", 1],
];

// The day number of an instant's calendar date in the zone, so whole days count dates.
const dayNumber = (date: Date, timeZone: string) =>
  Date.parse(new Intl.DateTimeFormat("en-CA", { timeZone }).format(date)) / 86_400_000;

/** "3 hours ago" up to 7 days, then the date. Days count calendar dates in the zone. */
export function formatRelative(value: string, timeZone: string, now: Date): string {
  const seconds = Math.round((new Date(value).getTime() - now.getTime()) / 1000);
  if (Math.abs(seconds) >= 7 * 86_400) {
    return formatDate(value, timeZone);
  }
  const format = new Intl.RelativeTimeFormat(locale, { numeric: "auto" });
  if (Math.abs(seconds) >= 86_400) {
    return format.format(dayNumber(new Date(value), timeZone) - dayNumber(now, timeZone), "day");
  }
  for (const [unit, size] of units) {
    if (Math.abs(seconds) >= size || unit === "second") {
      return format.format(Math.trunc(seconds / size), unit);
    }
  }
  return format.format(0, "second");
}

/** $4,250.00, always two decimals (PROD-39). */
export function formatMoney(amount: number, currency: string): string {
  return new Intl.NumberFormat(locale, {
    style: "currency",
    currency,
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(amount);
}

/** 7 h 30 min, from whole minutes. */
export function formatHours(minutes: number): string {
  const sign = minutes < 0 ? "-" : "";
  const total = Math.abs(Math.round(minutes));
  const hours = Math.floor(total / 60);
  const rest = total % 60;
  if (hours === 0) {
    return `${sign}${String(rest)} min`;
  }
  return rest === 0 ? `${sign}${String(hours)} h` : `${sign}${String(hours)} h ${String(rest)} min`;
}

/** 6 h × 1.50: holiday work with its multiplier. */
export function formatHolidayWork(minutes: number, multiplier: number): string {
  return `${formatHours(minutes)} × ${multiplier.toFixed(2)}`;
}

const twoDecimals = new Intl.NumberFormat(locale, { maximumFractionDigits: 2 });

/** 0.5 days, 1 day, 1.67 days: up to two decimals, trailing zeros dropped. */
export function formatDays(days: number): string {
  return formatCount(days, "day", "days");
}

/** Germany, from an ISO 3166 code; the code itself when the browser does not know it. */
export function formatCountry(code: string): string {
  return new Intl.DisplayNames(locale, { type: "region" }).of(code.toUpperCase()) ?? code;
}

/** US Dollar, from an ISO 4217 code; the code itself when the browser does not know it. */
export function formatCurrencyName(code: string): string {
  return new Intl.DisplayNames(locale, { type: "currency" }).of(code) ?? code;
}

/** A count with its noun: "1 person", "3 people". The noun follows the number as shown. */
export function formatCount(count: number, one: string, many: string): string {
  const shown = twoDecimals.format(count);
  return `${shown} ${Math.abs(Math.round(count * 100)) === 100 ? one : many}`;
}
