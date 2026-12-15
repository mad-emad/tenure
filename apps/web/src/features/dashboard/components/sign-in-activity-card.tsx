"use client";

import { Login2Icon } from "@solar-icons/react/linear/login-2";
import { ChartCard } from "@/components/shared/chart-card";
import { ErrorState } from "@/components/shared/error-state";
import { Skeleton } from "@/components/ui/skeleton";
import { useGetSignInActivity } from "@/lib/api/generated/activity/activity";
import { formatCount, formatShortDate } from "@/lib/format";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { SectionCard } from "@/components/shared/section-card";

// Sign-in activity (DASH-16): sign-ins per day for the last 7 days and their total, from
// Activity's endpoint.
export function SignInActivityCard() {
  const { organization } = useSession();
  const activity = useGetSignInActivity();

  if (activity.isPending) {
    return (
      <SectionCard title="Sign-in activity" icon={Login2Icon}>
        <Skeleton className="h-60 w-full" />
      </SectionCard>
    );
  }
  if (activity.isError) {
    return (
      <SectionCard title="Sign-in activity" icon={Login2Icon}>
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
      : `${formatCount(total, "sign-in", "sign-ins")} in the last 7 days; the busiest day was ${formatShortDate(busiest?.date ?? "", organization.timeZone)}.`;
  return (
    <ChartCard
      title="Sign-in activity"
      icon={Login2Icon}
      note={`${String(total)} in 7 days`}
      summary={summary}
      link={{ href: routes.admin.activity, label: "Audit trail" }}
      chart={{
        kind: "bar",
        categoryKey: "day",
        data: days.map((day) => ({
          day: formatShortDate(day.date, organization.timeZone),
          count: day.count,
        })),
        series: [{ key: "count", label: "Sign-ins", color: "foreground" }],
      }}
    />
  );
}
