import type { Metadata } from "next";
import { TeamCalendarPage } from "@/features/dashboard/components/team-calendar-page";

export const metadata: Metadata = { title: "Team calendar" };

export default function TeamCalendarRoute() {
  return <TeamCalendarPage />;
}
