import type { Metadata } from "next";
import { ShiftsPage } from "@/features/attendance/components/shifts-page";

export const metadata: Metadata = { title: "Shifts" };

export default function Page() {
  return <ShiftsPage />;
}
