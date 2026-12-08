import type { Metadata } from "next";
import { LeavePolicyPage } from "@/features/leave/components/leave-policy-page";

export const metadata: Metadata = { title: "Edit leave policy" };

export default async function RoutePage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <LeavePolicyPage id={id} />;
}
