import type { Metadata } from "next";
import { TeamOverviewPage } from "@/features/dashboard/components/team-overview-page";

export const metadata: Metadata = { title: "Team" };

export default function TeamPage() {
  return <TeamOverviewPage />;
}
