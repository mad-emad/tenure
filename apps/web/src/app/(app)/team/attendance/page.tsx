import type { Metadata } from "next";
import { TeamAttendancePage } from "@/features/attendance/components/team-attendance-page";

export const metadata: Metadata = { title: "Team attendance" };

export default function Page() {
  return <TeamAttendancePage />;
}
