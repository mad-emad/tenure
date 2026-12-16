import type { Metadata } from "next";
import { AnnouncementDetail } from "@/features/announcements/components/announcement-detail-page";

export const metadata: Metadata = { title: "Announcement" };

export default async function AnnouncementsDetailPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;
  return <AnnouncementDetail id={id} />;
}
