import { describe, expect, it } from "vitest";
import type { AttendanceStatus } from "@/lib/api/generated/model";
import { dayBadge } from "../attendance-display";
import { tileWord } from "./month-frame";

const statuses: AttendanceStatus[] = [
  "present",
  "halfDay",
  "absent",
  "incomplete",
  "notCheckedIn",
  "leave",
  "halfDayLeave",
  "holiday",
  "weekend",
];

describe("tileWord (UI-58)", () => {
  it("names every status a day can show, short enough for a phone's tile", () => {
    for (const status of statuses) {
      for (const isCurrentWorkDate of [false, true]) {
        const word = tileWord[dayBadge({ status, isCurrentWorkDate })];
        expect(word, status).toBeDefined();
        expect(word?.short.length, status).toBeLessThanOrEqual(5);
      }
    }
  });
});
