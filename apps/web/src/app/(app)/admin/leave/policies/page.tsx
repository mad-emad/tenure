import type { Metadata } from "next";
import { LeavePoliciesPage } from "@/features/leave/components/leave-policies-page";

export const metadata: Metadata = { title: "Leave policies" };

export default function RoutePage() {
  return <LeavePoliciesPage />;
}
