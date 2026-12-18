import { describe, expect, it } from "vitest";
import { type StatusTone, statuses } from "./status-tones";

// 07-testing.md TEST-35: every status has a label and a tone; UI-25's table, tone by tone.
const expected: Record<StatusTone, string[]> = {
  warning: [
    "Waiting",
    "Invited",
    "Expiring within 30 days",
    "Incomplete",
    "Checked in",
    "Released",
    "Leaving",
  ],
  success: ["Approved", "Verified", "Active", "Completed", "Accepted", "Available", "Present"],
  info: [
    "Paid",
    "Paid out",
    "Assigned",
    "Holiday",
    "Leave",
    "Half-day leave",
    "Half day",
    "Checked out",
    "On leave",
  ],
  danger: [
    "Rejected",
    "Expired",
    "Absent",
    "Lost",
    "Access suspended",
    "Declined",
    "Required outstanding",
  ],
  neutral: [
    "Draft",
    "Cancelled",
    "Ended",
    "Weekend",
    "Not checked in",
    "Not scheduled",
    "Disposed",
    "Under maintenance",
  ],
};

describe("the status table (10-interface.md UI-25)", () => {
  it.each(Object.entries(expected))("gives the %s tone to its statuses", (tone, labels) => {
    const actual = Object.values(statuses)
      .filter((status) => status.tone === tone)
      .map((status) => status.label);
    expect(actual).toEqual(labels);
  });

  it("gives every status a sentence-case label", () => {
    for (const { label } of Object.values(statuses)) {
      expect(label).toMatch(/^[A-Z][a-z0-9 -]*$/);
    }
  });
});
