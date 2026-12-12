"use client";

import { ChartCard } from "@/components/shared/chart-card";
import { ErrorState } from "@/components/shared/error-state";
import { Skeleton } from "@/components/ui/skeleton";
import { useGetSignInActivity } from "@/lib/api/generated/activity/activity";
import { formatCount, formatDate } from "@/lib/format";
import { useSession } from "@/lib/session/session-provider";
import { SectionCard } from "./section-card";

// Sign-in activity (DASH-16): sign-ins per day for the last 7 days and their total, from
// Activity's endpoint.
export function SignInActivityCard() {
  const { organization } = useSession();
  const activity = useGetSignInActivity();

  if (activity.isPending) {
    return (
      <SectionCard title="Sign-in activity">
        <Skeleton className="h-60 w-full" />
      </SectionCard>
    );
  }
  if (activity.isError) {
    return (
      <SectionCard title="Sign-in activity">
        <ErrorState error={activity.error} onRetry={() => void activity.refetch()} />
      </SectionCard>
    );
  }
  const { total, days } = activity.data;
  const busiest = days.reduce(
    (best, day) => (day.count > (best?.count ?? -1) ? day : best),
    days[0],
  );
  const summary =
    total === 0
      ? "No sign-ins in the last 7 days."
      : `${formatCount(total, "sign-in", "sign-ins")} in the last 7 days; the busiest day was ${formatDate(busiest?.date ?? "", organization.timeZone)}.`;
  return (
    <ChartCard
      title="Sign-in activity"
      summary={summary}
      chart={{
        kind: "bar",
        categoryKey: "day",
        data: days.map((day) => ({
          day: formatDate(day.date, organization.timeZone).replace(/, \d{4}$/, ""),
          count: day.count,
        })),
        series: [{ key: "count", label: "Sign-ins", color: "chart-1" }],
      }}
    />
  );
}
