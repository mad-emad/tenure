import type { Metadata } from "next";
import { AdminAttendancePage } from "@/features/attendance/components/admin-attendance-page";

export const metadata: Metadata = { title: "Attendance" };

export default function Page() {
  return <AdminAttendancePage />;
}
