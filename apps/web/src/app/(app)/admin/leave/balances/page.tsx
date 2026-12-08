import type { Metadata } from "next";
import { AdminLeaveBalancesPage } from "@/features/leave/components/admin-leave-balances-page";

export const metadata: Metadata = { title: "Leave balances" };

export default function RoutePage() {
  return <AdminLeaveBalancesPage />;
}
