import type { NullableOfDayOff } from "@/lib/api/generated/model";

const dayOffLabels = { holiday: "Holiday", weekend: "Weekend" } as const;

/** A day of the sign-in chart as its tooltip names it: "Dec 10", or "Dec 10 (Holiday)" on a day off. */
export function dayTitle(date: string, dayOff: NullableOfDayOff): string {
  return dayOff === null ? date : `${date} (${dayOffLabels[dayOff]})`;
}
