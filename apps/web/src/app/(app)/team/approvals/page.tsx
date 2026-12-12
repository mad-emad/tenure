import type { Metadata } from "next";
import { TeamApprovalsPage } from "@/features/dashboard/components/team-approvals-page";

export const metadata: Metadata = { title: "Approvals" };

export default function TeamApprovalsRoute() {
  return <TeamApprovalsPage />;
}
