import type { Metadata } from "next";
import { AdminCorrectionsPage } from "@/features/attendance/components/admin-corrections-page";

export const metadata: Metadata = { title: "Attendance corrections" };

export default function Page() {
  return <AdminCorrectionsPage />;
}
