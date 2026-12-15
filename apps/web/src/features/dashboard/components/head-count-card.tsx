import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import type { Route } from "next";
import type { ReactNode } from "react";
import { Buildings2Icon } from "@solar-icons/react/linear/buildings-2";
import { EmptyState } from "@/components/shared/empty-state";
import type { GetDashboardGroupCount, GetDashboardHeadCount } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { RowList, SectionCard } from "@/components/shared/section-card";
import { cn } from "@/lib/utils";
import { headCountDots } from "../dashboard-display";

/** A label and its count on one line, the count aligned at the end edge (UI-11). */
function CountRow({ label, count }: { label: ReactNode; count: number }) {
  return (
    <div className="flex items-baseline justify-between gap-4 py-2 text-sm">
      <dt className="min-w-0 truncate">{label}</dt>
      <dd className="font-medium tabular-nums">{count}</dd>
    </div>
  );
}

const buckets = [
  { key: "registered", label: "Registered", mark: "bg-foreground" },
  { key: "yetToRegister", label: "Yet to register", mark: "bg-foreground/35" },
  { key: "notInvited", label: "Not invited", mark: "border border-foreground/60" },
] as const;

// Head count (DASH-10): the total, a dot per person in the mark of their registration bucket
// (shared out over 100 dots in a larger organization), and the three buckets, which add up to it.
export function HeadCountCard({ headCount }: { headCount: GetDashboardHeadCount }) {
  const dots = headCountDots(buckets.map((bucket) => headCount[bucket.key]));
  return (
    <SectionCard
      title="Head count"
      icon={UsersGroupRoundedIcon}
      link={{ href: routes.admin.employees, label: "All employees" }}
    >
      <p className="flex items-baseline gap-2">
        <span className="text-4xl leading-none font-semibold tracking-tight tabular-nums">
          {headCount.total}
        </span>
        <span className="text-sm text-muted-foreground">
          {headCount.total === 1 ? "current employee" : "current employees"}
        </span>
      </p>
      <div aria-hidden className="flex flex-wrap gap-1.5 rounded-lg bg-background p-4">
        {dots.map((bucket, index) => (
          // oxlint-disable-next-line react/no-array-index-key -- the dots are alike and keep their order
          <span key={index} className={cn("size-2 rounded-full", buckets[bucket]?.mark)} />
        ))}
      </div>
      <RowList as="dl">
        {buckets.map((bucket) => (
          <CountRow
            key={bucket.key}
            label={
              <span className="flex items-center gap-2">
                <span aria-hidden className={cn("size-2 shrink-0 rounded-full", bucket.mark)} />
                {bucket.label}
              </span>
            }
            count={headCount[bucket.key]}
          />
        ))}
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
