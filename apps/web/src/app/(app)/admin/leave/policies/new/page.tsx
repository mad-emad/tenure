import type { Metadata } from "next";
import { LeavePolicyPage } from "@/features/leave/components/leave-policy-page";

export const metadata: Metadata = { title: "New leave policy" };

export default function RoutePage() {
  return <LeavePolicyPage />;
}
