// The one table where a status meets a colour (10-interface.md UI-24, UI-25). Keys are the
// camelCase enum values of the API (05-architecture.md API-61). The table is keyed by plain strings
// rather than the generated status unions, because one status word (`waiting`, `approved`) is
// shared by many modules' enums and is coloured once here, and some rows are states the screens
// derive (`expiringSoon`, `checkedIn`) that no API enum carries.

export type StatusTone = "warning" | "success" | "info" | "danger" | "neutral";

export const statuses = {
  waiting: { label: "Waiting", tone: "warning" },
  invited: { label: "Invited", tone: "warning" },
  expiringSoon: { label: "Expiring within 30 days", tone: "warning" },
  incomplete: { label: "Incomplete", tone: "warning" },
  checkedIn: { label: "Checked in", tone: "warning" },
  released: { label: "Released", tone: "warning" },
  leaving: { label: "Leaving", tone: "warning" },
  approved: { label: "Approved", tone: "success" },
  verified: { label: "Verified", tone: "success" },
  active: { label: "Active", tone: "success" },
  completed: { label: "Completed", tone: "success" },
  accepted: { label: "Accepted", tone: "success" },
  available: { label: "Available", tone: "success" },
  present: { label: "Present", tone: "success" },
  paid: { label: "Paid", tone: "info" },
  paidOut: { label: "Paid out", tone: "info" },
  assigned: { label: "Assigned", tone: "info" },
  holiday: { label: "Holiday", tone: "info" },
  leave: { label: "Leave", tone: "info" },
  halfDayLeave: { label: "Half-day leave", tone: "info" },
  halfDay: { label: "Half day", tone: "info" },
  checkedOut: { label: "Checked out", tone: "info" },
  onLeave: { label: "On leave", tone: "info" },
  rejected: { label: "Rejected", tone: "danger" },
  expired: { label: "Expired", tone: "danger" },
  absent: { label: "Absent", tone: "danger" },
  lost: { label: "Lost", tone: "danger" },
  accessSuspended: { label: "Access suspended", tone: "danger" },
  declined: { label: "Declined", tone: "danger" },
  requiredOutstanding: { label: "Required outstanding", tone: "danger" },
  draft: { label: "Draft", tone: "neutral" },
  cancelled: { label: "Cancelled", tone: "neutral" },
  ended: { label: "Ended", tone: "neutral" },
  weekend: { label: "Weekend", tone: "neutral" },
  notCheckedIn: { label: "Not checked in", tone: "neutral" },
  notScheduled: { label: "Not scheduled", tone: "neutral" },
  disposed: { label: "Disposed", tone: "neutral" },
  underMaintenance: { label: "Under maintenance", tone: "neutral" },
} as const satisfies Record<string, { label: string; tone: StatusTone }>;

export type Status = keyof typeof statuses;

/** The label and tone of a status. */
export function statusStyle(status: Status): { label: string; tone: StatusTone } {
  return statuses[status];
}
