"use client";

import type { ComponentType } from "react";
import { useListAnnouncements } from "@/lib/api/generated/announcements/announcements";
import { useGetMyAttendance, useGetMyShift } from "@/lib/api/generated/attendance/attendance";
import { useGetMyHome } from "@/lib/api/generated/dashboard/dashboard";
import { useGetMyLeaveBalances } from "@/lib/api/generated/leave/leave";
import type {
  GetMyAttendanceResponse,
  GetMyHomeResponse,
  GetMyShiftHolidayItem,
  ListAnnouncementsItem,
  TodayResponse,
} from "@/lib/api/generated/model";
import { useSession } from "@/lib/session/session-provider";
import { useNow } from "@/lib/use-now";
import { greeting } from "../../dashboard-display";
import { type BalanceRow, balanceRows } from "../../home-model";

/** Attendance's check-in button, passed in by the route (a feature never imports another). */
export type CheckInButton = ComponentType<{
  today: TodayResponse;
  variant?: "default" | "secondary" | "outline";
  className?: string;
}>;

/**
 * Everything a home design draws, read once for the page: the same reads as the cards of the
 * current home (DASH-20 to DASH-26), so every design shows the same facts.
 */
export type HomeData = {
  first: string;
  name: string;
  pictureUrl: string | null;
  greeting: string;
  timeZone: string;
  /** This minute; it moves on while the page stays open, so clocks and hours stay true. */
  now: Date;
  home: GetMyHomeResponse;
  today: TodayResponse;
  attendance: GetMyAttendanceResponse;
  balances: BalanceRow[];
  announcements: ListAnnouncementsItem[];
  holidays: GetMyShiftHolidayItem[];
};

export type HomeDesignProps = { data: HomeData; checkIn: CheckInButton };

type HomeRead = {
  data: HomeData | undefined;
  error: ReturnType<typeof useGetMyHome>["error"];
  retry: () => void;
};

export function useHomeData(): HomeRead {
  const { user, organization } = useSession();
  const home = useGetMyHome();
  const attendance = useGetMyAttendance();
  const balances = useGetMyLeaveBalances();
  const announcements = useListAnnouncements({ pageSize: 3 });
  const shift = useGetMyShift();
  const now = useNow(30_000);
  const reads = [home, attendance, balances, announcements, shift];
  const failed = reads.find((read) => read.isError);
  const retry = () => {
    for (const read of reads) {
      if (read.isError) {
        void read.refetch();
      }
    }
  };
  if (failed !== undefined) {
    return { data: undefined, error: failed.error, retry };
  }
  if (
    home.data === undefined ||
    attendance.data === undefined ||
    balances.data === undefined ||
    announcements.data === undefined ||
    shift.data === undefined
  ) {
    return { data: undefined, error: null, retry };
  }
  return {
    error: null,
    retry,
    data: {
      first: user.displayName.trim().split(/\s+/)[0] ?? user.displayName,
      name: user.displayName,
      pictureUrl: user.pictureUrl,
      greeting: greeting(now, organization.timeZone),
      timeZone: organization.timeZone,
      now,
      home: home.data,
      today: attendance.data.today,
      attendance: attendance.data,
      balances: balanceRows(balances.data.policies),
      announcements: announcements.data.items,
      holidays: shift.data.holidays
        .filter((holiday) => holiday.date >= home.data.today)
        .toSorted((a, b) => a.date.localeCompare(b.date)),
    },
  };
}
