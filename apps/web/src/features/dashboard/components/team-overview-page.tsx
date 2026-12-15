"use client";

import { AirplaneIcon } from "@solar-icons/react/linear/airplane";
import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { StatCard } from "@/components/shared/stat-card";
import { StatusBadge } from "@/components/shared/status-badge";
import { useGetTeamOverview, useListTeamWaiting } from "@/lib/api/generated/dashboard/dashboard";
import { useGetTeamLeaveCalendar } from "@/lib/api/generated/leave/leave";
import type { GetTeamOverviewMember } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { addDays, awayDays, teamDayText } from "../dashboard-display";
import { PersonList } from "./person-list";
import { CardGrid, QuerySection, SectionCard } from "@/components/shared/section-card";

// My team's overview (DASH-31, DASH-33): each direct report's day, who is away this week and
// how many of their requests wait for the manager.
export function TeamOverviewPage() {
  const overview = useGetTeamOverview();

  if (overview.isPending) {
    return <PageSkeleton />;
  }
  if (overview.isError) {
    return (
      <Page>
        <PageHeader title="Team" />
        <ErrorState variant="page" error={overview.error} onRetry={() => void overview.refetch()} />
      </Page>
    );
  }
  const { today, members } = overview.data;
  return (
    <Page>
      <PageHeader title="Team" description="Your direct reports today." />
      <CardGrid>
        <SectionCard
          title="Today"
          icon={UsersGroupRoundedIcon}
          className="md:col-span-2 xl:col-span-2"
        >
          <TeamToday members={members} />
        </SectionCard>
        <div className="flex flex-col gap-4">
          <WaitingCount />
          <WhoIsAway today={today} />
        </div>
      </CardGrid>
    </Page>
  );
}

function TeamToday({ members }: { members: GetTeamOverviewMember[] }) {
  return (
    <PersonList
      icon={UsersGroupRoundedIcon}
      empty="No one reports to you today."
      rows={members.map((member) => ({
        key: member.person.id,
        person: member.person,
        trailing: (
          <span className="flex flex-col items-end gap-1">
            <TodayLabel member={member} />
            {member.leavingOn === null ? null : (
              <span className="text-xs">
                Leaving on <DateText value={member.leavingOn} />
              </span>
            )}
          </span>
        ),
      }))}
    />
  );
}

// The label in the status colours where one exists; a half day reads as its full sentence.
function TodayLabel({ member }: { member: GetTeamOverviewMember }) {
  const status = member.today.status;
  if (status === "halfDayLeave") {
    return <span className="text-sm text-foreground">{teamDayText(member.today)}</span>;
  }
  return <StatusBadge status={status} />;
}

function WaitingCount() {
  const waiting = useListTeamWaiting({ pageSize: 1 });
  return (
    <StatCard
      caption="Waiting for you"
      value={waiting.data?.total ?? "–"}
      trend={
        waiting.isError
          ? "The count could not be loaded."
          : "Requests from your direct reports, oldest first"
      }
      link={{ href: routes.team.approvals, label: "Approvals" }}
    />
  );
}

// Who is away (DASH-33): approved leave from today to today + 6, by day, with the portion.
function WhoIsAway({ today }: { today: string }) {
  const calendar = useGetTeamLeaveCalendar({ from: today, to: addDays(today, 6) });
  return (
    <QuerySection
      title="Who is away"
      icon={AirplaneIcon}
      link={{ href: routes.team.calendar, label: "Team calendar" }}
      query={calendar}
    >
      {(data) => {
        const days = awayDays(data.leave, today);
        if (days.length === 0) {
          return <EmptyState icon={AirplaneIcon} title="No one is away in the next 7 days." />;
        }
        return (
          <ul className="flex flex-col gap-4">
            {days.map((day) => (
              <li key={day.date} className="flex flex-col gap-1 text-sm">
                <span className="font-medium">
                  {day.date === today ? "Today" : <DateText value={day.date} />}
                </span>
                <ul className="flex flex-col gap-1 text-muted-foreground">
                  {day.people.map((person) => (
                    <li key={person.id} className="flex justify-between gap-4">
                      <span className="min-w-0 truncate text-foreground">{person.name}</span>
                      <span className="shrink-0">{person.portion}</span>
                    </li>
                  ))}
                </ul>
              </li>
            ))}
          </ul>
        );
      }}
    </QuerySection>
  );
}
