import type { Metadata } from "next";
import { AdminLeavePage } from "@/features/leave/components/admin-leave-page";

export const metadata: Metadata = { title: "Leave requests" };

export default function RoutePage() {
  return <AdminLeavePage />;
}
