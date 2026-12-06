import type { Metadata } from "next";
import { PlaceholderPage } from "@/components/shared/placeholder-page";

export const metadata: Metadata = { title: "My attendance" };

export default function AttendancePage() {
  return <PlaceholderPage title="My attendance" />;
}
