import type { Metadata } from "next";
import { CorrectionDetailPage } from "@/features/attendance/components/correction-detail-page";

export const metadata: Metadata = { title: "Attendance correction" };

export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <CorrectionDetailPage id={id} />;
}
