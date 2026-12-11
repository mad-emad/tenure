import type { Metadata } from "next";
import { AnnouncementFeed } from "@/features/announcements/components/announcements-page";

export const metadata: Metadata = { title: "Announcements" };

export default function AnnouncementsPage() {
  return <AnnouncementFeed />;
}
