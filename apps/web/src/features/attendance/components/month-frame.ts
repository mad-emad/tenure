import type { Status, StatusTone } from "@/components/shared/status-tones";

// The month card of My attendance (UI-58) is laid out as one table: a week label, seven days and
// the week's hours. Every row of the card (the weekday header and each week) takes its columns
// from these classes, so every edge falls on the same lines. In a
// narrow card the two side columns fold under the days as a caption, and only the seven days
// remain. The day dialog takes its tones from here too, so a day looks the same in both.

/**
 * The week number's column, as wide as the 28 px circle that marks this week's number; it exists
 * from a 512 px wide card. Every column of a row is 8 px from the next, the gutter of the days.
 */
export const weekColumn = "@lg/month:w-7 @lg/month:shrink-0";

/** The week's hours column, as wide as its ring and figure; it exists from a 512 px wide card. */
export const hoursColumn = "@lg/month:w-20 @lg/month:shrink-0";

/** The seven days, on gutters as wide as the space between the rows. */
export const dayColumns = "grid min-w-0 flex-1 grid-cols-7 gap-1 @sm/month:gap-2";

// A tile takes its status's tone (UI-25): the tone's tint under its own text colour. A day out of
// play (a weekend, a day not checked in) is a quiet grey tile.
export const tileTone: Record<StatusTone, string> = {
  success: "bg-success-subtle text-success-foreground",
  warning: "bg-warning-subtle text-warning-foreground",
  info: "bg-info-subtle text-info-foreground",
  danger: "bg-danger-subtle text-danger-foreground",
  neutral: "bg-muted text-muted-foreground",
};

/** A solid mark in a tone: a session on the day's time track and the key's dot for it. */
export const markTone: Record<StatusTone, string> = {
  success: "bg-success-foreground",
  warning: "bg-warning-foreground",
  info: "bg-info-foreground",
  danger: "bg-danger-foreground",
  neutral: "bg-muted-foreground",
};

/** A day's arc on its week's ring: the colour its tile's number is written in. */
export const ringTone: Record<StatusTone, string> = {
  success: "stroke-success-foreground",
  warning: "stroke-warning-foreground",
  info: "stroke-info-foreground",
  danger: "stroke-danger-foreground",
  neutral: "stroke-muted-foreground",
};

// A tile with no hours to show names its status where the hours would be (UI-58), so the card
// needs no legend. Each word stays on one line: in full from a roomy card, where a tile's text
// is about 56 px wide, and short in a narrower one, where a whole tile is about 36 px. Leave and a
// holiday share a tone (UI-25); their words tell them apart. Every status `dayBadge` gives a day
// has a word; the day dialog names the status in full.
export const tileWord: Partial<Record<Status, { full: string; short: string }>> = {
  present: { full: "Present", short: "Pres." },
  halfDay: { full: "Half day", short: "Half" },
  checkedIn: { full: "Working", short: "In" },
  incomplete: { full: "Incompl.", short: "Inc." },
  absent: { full: "Absent", short: "Abs." },
  leave: { full: "Leave", short: "Leave" },
  halfDayLeave: { full: "½ leave", short: "½ lv" },
  holiday: { full: "Holiday", short: "Hol." },
  weekend: { full: "Weekend", short: "Wknd" },
  notCheckedIn: { full: "No entry", short: "None" },
};
