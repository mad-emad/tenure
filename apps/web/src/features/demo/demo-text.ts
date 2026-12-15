import type { DemoCounts, DemoPersonKey } from "@/lib/api/generated/model";

// The words of the demo pages and bar (09-demo.md §2.4, §4.3, §7), as pure functions of the data.

const minute = 60_000;

/** The demo bar's role names (§4.3). */
export const roleLabels: Record<DemoPersonKey, string> = {
  hrAdmin: "HR Admin",
  teamLead: "Team lead",
  contributor: "Contributor",
};

/** "Amara" from "Amara Okafor". */
export function firstName(name: string): string {
  return name.trim().split(/\s+/)[0] ?? name;
}

/** Whole minutes from `now` to `expiresAt`, never below zero. */
function minutesLeft(expiresAt: string, now: Date): number {
  return Math.max(0, Math.ceil((Date.parse(expiresAt) - now.getTime()) / minute));
}

/** "3 h 40 min", "4 h" or "12 min". */
export function durationText(minutes: number): string {
  const hours = Math.floor(minutes / 60);
  const rest = minutes % 60;
  if (hours === 0) {
    return `${rest} min`;
  }
  return rest === 0 ? `${hours} h` : `${hours} h ${rest} min`;
}

/** The bar's time left, and whether it is under 15 minutes (the warning style). */
export function timeLeft(expiresAt: string, now: Date): { text: string; soon: boolean } {
  const minutes = minutesLeft(expiresAt, now);
  return { text: durationText(minutes), soon: minutes < 15 };
}

/** The time left as a running clock, "07:47:12", never below zero (the bar's menu on a tablet). */
export function clockText(expiresAt: string, now: Date): string {
  const seconds = Math.max(0, Math.floor((Date.parse(expiresAt) - now.getTime()) / 1000));
  const parts = [Math.floor(seconds / 3600), Math.floor(seconds / 60) % 60, seconds % 60];
  return parts.map((part) => String(part).padStart(2, "0")).join(":");
}

/** "It will be deleted at 16:42 (in 4 hours)." in the visitor's own time (§2.4). */
export function deletionLine(expiresAt: string, now: Date, timeZone?: string): string {
  const at = new Intl.DateTimeFormat("en-GB", {
    hour: "2-digit",
    minute: "2-digit",
    hourCycle: "h23",
    timeZone,
  }).format(new Date(expiresAt));
  const minutes = minutesLeft(expiresAt, now);
  const hours = minutes / 60;
  const span =
    minutes > 0 && minutes % 60 === 0
      ? `${hours} ${hours === 1 ? "hour" : "hours"}`
      : durationText(minutes);
  return `It will be deleted at ${at} (in ${span}).`;
}

/** "56 people · 6 departments · 14 requests waiting for a decision · 2,214 days of attendance". */
export function countsLine(counts: DemoCounts): string {
  const number = new Intl.NumberFormat("en-US");
  return [
    `${number.format(counts.people)} people`,
    `${number.format(counts.departments)} departments`,
    `${number.format(counts.waitingForDecision)} requests waiting for a decision`,
    `${number.format(counts.attendanceDays)} days of attendance`,
  ].join(" · ");
}

/** The address limit's page (DEMO-50); the API's detail says how long to wait. */
export function addressLimitText(detail: string | undefined): string {
  const lead = "Several demos were started from your network recently.";
  return detail === undefined ? lead : `${lead} ${detail}`;
}
