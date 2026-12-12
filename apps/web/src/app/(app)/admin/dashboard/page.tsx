import type { Metadata } from "next";
import { AdminDashboardPage } from "@/features/dashboard/components/admin-dashboard-page";

export const metadata: Metadata = { title: "Dashboard" };

export default function AdminDashboardRoute() {
  return <AdminDashboardPage />;
}
