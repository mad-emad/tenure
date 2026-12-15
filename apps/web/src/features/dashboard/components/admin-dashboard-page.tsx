"use client";

import { CakeIcon } from "@solar-icons/react/linear/cake";
import { ConfettiIcon } from "@solar-icons/react/linear/confetti";
import { Logout2Icon } from "@solar-icons/react/linear/logout-2";
import { UserPlusRoundedIcon } from "@solar-icons/react/linear/user-plus-rounded";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { useGetDashboard } from "@/lib/api/generated/dashboard/dashboard";
import type { GetDashboardResponse } from "@/lib/api/generated/model";
import { formatCount } from "@/lib/format";
import { routes } from "@/lib/routes";
import { HeadCountCard, OrgUnitCard } from "./head-count-card";
import { PersonList } from "./person-list";
import { CardGrid, SectionCard } from "@/components/shared/section-card";
import { SignInActivityCard } from "./sign-in-activity-card";
import { WaitingDecisionsCard } from "./waiting-decisions-card";

const endReasons = { resigned: "Resigned", terminated: "Terminated", other: "Other" } as const;

// The organization dashboard (02-rules/dashboard-and-activity.md DASH-10 to DASH-16): every
// figure comes from one request; the sign-in chart reads Activity's own endpoint.
export function AdminDashboardPage() {
  const dashboard = useGetDashboard();

  if (dashboard.isPending) {
    return <PageSkeleton />;
  }
  if (dashboard.isError) {
    return (
      <Page>
        <PageHeader title="Dashboard" />
        <ErrorState
          variant="page"
          error={dashboard.error}
          onRetry={() => void dashboard.refetch()}
        />
      </Page>
    );
  }
  return (
    <Page>
      <PageHeader title="Dashboard" />
      <CardGrid>
        <HeadCountCard headCount={dashboard.data.headCount} />
        <WaitingDecisionsCard waiting={dashboard.data.waiting} />
        <SignInActivityCard />
        <PeopleCards data={dashboard.data} />
        <OrgUnitCard
          title="People by company"
          groups={dashboard.data.headCount.byCompany}
          link={{ href: routes.admin.companies, label: "Companies" }}
        />
        <OrgUnitCard
          title="People by department"
          groups={dashboard.data.headCount.byDepartment}
          link={{ href: routes.admin.departments, label: "Departments" }}
        />
      </CardGrid>
    </Page>
  );
}

function PeopleCards({ data }: { data: GetDashboardResponse }) {
  const directory = { href: routes.admin.employees, label: "All employees" } as const;
  return (
    <>
      <SectionCard title="New hires" link={directory}>
        <PersonList
          icon={UserPlusRoundedIcon}
          empty="No one joins within 14 days of today."
          rows={data.newHires.map((row) => ({
            key: row.person.id,
            person: row.person,
            trailing: <DateText value={row.date} />,
          }))}
        />
      </SectionCard>
      <SectionCard title="Leaving" link={{ href: routes.admin.exits, label: "Exits" }}>
        <PersonList
          icon={Logout2Icon}
          empty="No one leaves within 14 days of today."
          rows={data.leaving.map((row) => ({
            key: row.person.id,
            person: row.person,
            trailing: (
              <span className="flex flex-col items-end">
                <DateText value={row.date} />
                {row.endReason === null ? null : (
                  <span className="text-xs">{endReasons[row.endReason]}</span>
                )}
              </span>
            ),
          }))}
        />
      </SectionCard>
      <SectionCard title="Birthdays" link={directory}>
        <PersonList
          icon={CakeIcon}
          empty="No birthdays within 7 days of today."
          rows={data.birthdays.map((row) => ({
            key: row.person.id,
            person: row.person,
            trailing: <DateText value={row.date} />,
          }))}
        />
      </SectionCard>
      <SectionCard title="Work anniversaries" link={directory}>
        <PersonList
          icon={ConfettiIcon}
          empty="No work anniversaries within 7 days of today."
          rows={data.anniversaries.map((row) => ({
            key: row.person.id,
            person: row.person,
            trailing: (
              <span className="flex flex-col items-end">
                <DateText value={row.date} />
                <span className="text-xs">{formatCount(row.years, "year", "years")}</span>
              </span>
            ),
          }))}
        />
      </SectionCard>
    </>
  );
}
