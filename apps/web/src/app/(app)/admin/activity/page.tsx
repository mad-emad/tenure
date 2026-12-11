import type { Metadata } from "next";
import { ActivityPage } from "@/features/activity/components/activity-page";

export const metadata: Metadata = { title: "Audit trail" };

export default function AdminActivityPage() {
  return <ActivityPage />;
}
