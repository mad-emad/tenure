import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import type { Route } from "next";
import { Buildings2Icon } from "@solar-icons/react/linear/buildings-2";
import { EmptyState } from "@/components/shared/empty-state";
import type { GetDashboardGroupCount, GetDashboardHeadCount } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { RowList, SectionCard } from "@/components/shared/section-card";

/** A label and its count on one line, the count aligned at the end edge (UI-11). */
function CountRow({ label, count }: { label: string; count: number }) {
  return (
    <div className="flex items-baseline justify-between gap-4 py-2 text-sm">
      <dt className="min-w-0 truncate">{label}</dt>
      <dd className="font-medium tabular-nums">{count}</dd>
    </div>
  );
}

// Head count (DASH-10): the total and its three registration buckets, which add up to it.
export function HeadCountCard({ headCount }: { headCount: GetDashboardHeadCount }) {
  return (
    <SectionCard
      title="Head count"
      icon={UsersGroupRoundedIcon}
      link={{ href: routes.admin.employees, label: "All employees" }}
    >
      <div className="flex flex-col gap-1">
        <p className="text-2xl font-semibold tabular-nums">{headCount.total}</p>
        <p className="text-sm text-muted-foreground">Employees whose employment has not ended</p>
      </div>
      <RowList as="dl">
        <CountRow label="Registered" count={headCount.registered} />
        <CountRow label="Yet to register" count={headCount.yetToRegister} />
        <CountRow label="Not invited" count={headCount.notInvited} />
      </RowList>
    </SectionCard>
  );
}

// Head count by company or by department (the demo story's dashboard, 09-demo.md).
export function OrgUnitCard({
  title,
  icon,
  groups,
  link,
}: {
  title: string;
  icon: SolarIcon;
  groups: GetDashboardGroupCount[];
  link: { href: Route; label: string };
}) {
  return (
    <SectionCard title={title} icon={icon} link={link}>
      {groups.length === 0 ? (
        <EmptyState icon={Buildings2Icon} title="No employees yet." />
      ) : (
        <RowList as="dl">
          {groups.map((group) => (
            <CountRow
              key={group.id ?? "none"}
              label={group.id === null ? "No department" : group.name}
              count={group.count}
            />
          ))}
        </RowList>
      )}
    </SectionCard>
  );
}
