import type { Route } from "next";
import { Building2Icon } from "lucide-react";
import { EmptyState } from "@/components/shared/empty-state";
import type { GetDashboardGroupCount, GetDashboardHeadCount } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { SectionCard } from "./section-card";

/** A label and its count on one line, the count aligned at the end edge (UI-11). */
export function CountRow({ label, count }: { label: string; count: number }) {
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
    <SectionCard title="Head count" link={{ href: routes.admin.employees, label: "All employees" }}>
      <p className="text-2xl font-semibold tracking-tight tabular-nums">{headCount.total}</p>
      <p className="text-sm text-muted-foreground">Employees whose employment has not ended</p>
      <dl className="mt-2 flex flex-col divide-y">
        <CountRow label="Registered" count={headCount.registered} />
        <CountRow label="Yet to register" count={headCount.yetToRegister} />
        <CountRow label="Not invited" count={headCount.notInvited} />
      </dl>
    </SectionCard>
  );
}

// Head count by company or by department (the demo story's dashboard, 09-demo.md).
export function OrgUnitCard({
  title,
  groups,
  link,
}: {
  title: string;
  groups: GetDashboardGroupCount[];
  link: { href: Route; label: string };
}) {
  return (
    <SectionCard title={title} link={link}>
      {groups.length === 0 ? (
        <EmptyState icon={Building2Icon} title="No employees yet." />
      ) : (
        <dl className="flex flex-col divide-y">
          {groups.map((group) => (
            <CountRow
              key={group.id ?? "none"}
              label={group.id === null ? "No department" : group.name}
              count={group.count}
            />
          ))}
        </dl>
      )}
    </SectionCard>
  );
}
