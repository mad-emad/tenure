"use client";

import { CheckInCard } from "@/features/attendance/components/check-in-card";
import { HomePage } from "@/features/dashboard/components/home-page";

// The employee home places Attendance's check-in card inside Dashboard's page, because a
// feature never imports another (05-architecture.md; DASH-20).
export function HomeView() {
  return <HomePage checkInCard={CheckInCard} />;
}
