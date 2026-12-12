"use client";

import type { ComponentType } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { StatCard } from "@/components/shared/stat-card";
import { Card } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { useGetMyAttendance } from "@/lib/api/generated/attendance/attendance";
import { useGetMyHome } from "@/lib/api/generated/dashboard/dashboard";
import type { GetMyHomeResponse, TodayResponse } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import {
  AnnouncementsCard,
  BalancesCard,
  CelebrationsCard,
  HolidaysCard,
  MyRequestsCard,
} from "./home-cards";
import { CardGrid } from "./section-card";

// The employee home (02-rules/dashboard-and-activity.md DASH-20 to DASH-26). The check-in card
// belongs to Attendance, so the route passes it in as `checkInCard` (a feature never imports
// another); every other card reads its module's own endpoint.
type CheckInCard = ComponentType<{ today: TodayResponse }>;

export function HomePage({ checkInCard }: { checkInCard: CheckInCard }) {
  const { user } = useSession();
  const home = useGetMyHome();

  if (home.isPending) {
    return <PageSkeleton />;
  }
  if (home.isError) {
    return (
      <Page>
        <PageHeader title="Home" />
        <ErrorState variant="page" error={home.error} onRetry={() => void home.refetch()} />
      </Page>
    );
  }
  return (
    <Page>
      <PageHeader title="Home" description={`Welcome back, ${user.displayName}.`} />
      <TodaySection checkInCard={checkInCard} />
      <ForYou home={home.data} />
      <CardGrid>
        <BalancesCard />
        <MyRequestsCard home={home.data} />
        <AnnouncementsCard />
        <HolidaysCard today={home.data.today} />
        <CelebrationsCard celebrations={home.data.celebrations} />
      </CardGrid>
    </Page>
  );
}

// Today (DASH-20): Attendance's check-in card over the person's own attendance.
function TodaySection({ checkInCard: CheckIn }: { checkInCard: CheckInCard }) {
  const attendance = useGetMyAttendance();
  if (attendance.isPending) {
    return (
      <Card className="p-4 md:p-6">
        <Skeleton className="h-16 w-full" />
      </Card>
    );
  }
  if (attendance.isError) {
    return (
      <Card>
        <ErrorState error={attendance.error} onRetry={() => void attendance.refetch()} />
      </Card>
    );
  }
  return <CheckIn today={attendance.data.today} />;
}

// Waiting for you and Feedback requests (DASH-25): only for the people they concern.
function ForYou({ home }: { home: GetMyHomeResponse }) {
  if (home.waitingForYou === null && home.feedbackRequests === 0) {
    return null;
  }
  return (
    <CardGrid>
      {home.waitingForYou === null ? null : (
        <StatCard
          caption="Waiting for you"
          value={home.waitingForYou}
          trend="Your direct reports' requests you can decide now"
          link={{ href: routes.team.approvals, label: "Open My team" }}
        />
      )}
      {home.feedbackRequests === 0 ? null : (
        <StatCard
          caption="Feedback requests"
          value={home.feedbackRequests}
          trend="Candidate tasks waiting for your feedback"
          link={{ href: routes.feedbackRequests, label: "Give feedback" }}
        />
      )}
    </CardGrid>
  );
}
