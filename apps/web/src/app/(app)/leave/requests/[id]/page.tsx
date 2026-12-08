import type { Metadata } from "next";
import { LeaveDetailPage } from "@/features/leave/components/leave-detail-page";

export const metadata: Metadata = { title: "Leave request" };

export default async function RoutePage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <LeaveDetailPage id={id} />;
}
