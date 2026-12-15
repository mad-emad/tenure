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
import { dayTitle } from "../day-title";

// Sign-in activity (DASH-16): sign-ins and the people absent on each of the last 7 days, from
// Activity's endpoint, as two soft areas in the foreground's shades. A holiday or a weekend says so
// in its tooltip ("Dec 10 (Holiday)"), so a day with no sign-ins reads as a day off.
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
  const absent = days.reduce((sum, day) => sum + day.absent, 0);
  const signIns =
    total === 0
      ? "No sign-ins in the last 7 days."
      : `${formatCount(total, "sign-in", "sign-ins")} in the last 7 days; the busiest day was ${formatShortDate(busiest?.date ?? "", organization.timeZone)}.`;
  const summary = `${signIns} ${formatCount(absent, "absence", "absences")} in the same days.`;
  return (
    <ChartCard
      title="Sign-in activity"
      icon={Login2Icon}
      summary={summary}
      link={{ href: routes.admin.activity, label: "Audit trail" }}
      chart={{
        kind: "area",
        categoryKey: "day",
        titleKey: "title",
        data: days.map((day) => ({
          day: formatShortDate(day.date, organization.timeZone),
          title: dayTitle(formatShortDate(day.date, organization.timeZone), day.dayOff),
          count: day.count,
          absent: day.absent,
        })),
        series: [
          { key: "count", label: "Sign-ins", color: "foreground" },
          { key: "absent", label: "Absent", color: "muted-foreground" },
        ],
      }}
    />
  );
}
