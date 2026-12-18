"use client";

import { CheckInButton } from "@/features/attendance/components/check-in-button";
import { CheckInCard } from "@/features/attendance/components/check-in-card";
import { HomePage } from "@/features/dashboard/components/home-page";

// The employee home places Attendance's check-in card and button inside Dashboard's page, because a
// feature never imports another (05-architecture.md; DASH-20).
export function HomeView() {
  return <HomePage checkInCard={CheckInCard} checkInButton={CheckInButton} />;
}
