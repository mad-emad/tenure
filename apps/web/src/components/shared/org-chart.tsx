"use client";

import { ListIcon } from "@solar-icons/react/linear/list";
import { StructureIcon } from "@solar-icons/react/linear/structure";
import dynamic from "next/dynamic";
import { useState } from "react";
import { Card } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { tabListClasses, tabTriggerClasses } from "@/components/ui/tabs";
import { useIsMobile } from "@/components/ui/use-is-mobile";
import { cn } from "@/lib/utils";
import { type OrgNode, reportsText } from "./org-chart-types";
import { UserCell } from "./user-cell";

// The tree library is loaded on demand, only when the tree is shown (PERF).
const OrgChartTree = dynamic(
  () => import("./org-chart-tree").then((module) => module.OrgChartTree),
  {
    ssr: false,
    loading: () => <Skeleton className="h-canvas min-h-96 w-full rounded-xl" />,
  },
);

export type OrgView = "tree" | "list";

/** The chart's view: the tree from `md` up and the list below, until the person chooses one. */
export function useOrgView(): [OrgView, (view: OrgView) => void] {
  const isMobile = useIsMobile();
  const [chosen, setChosen] = useState<OrgView | null>(null);
  return [chosen ?? (isMobile ? "list" : "tree"), setChosen];
}

const views = [
  { value: "tree", label: "Tree", icon: StructureIcon },
  { value: "list", label: "List", icon: ListIcon },
] as const;

// The switch between the tree and the list. It looks like the tab strip and is as tall as a
// field, so it sits on one row with the page's filters.
export function OrgViewToggle({
  view,
  onChange,
  className,
}: {
  view: OrgView;
  onChange: (view: OrgView) => void;
  className?: string;
}) {
  return (
    <fieldset data-print="hide" className={cn(tabListClasses, "min-w-0", className)}>
      <legend className="sr-only">View</legend>
      {views.map(({ value, label, icon: Icon }) => (
        <button
          key={value}
          type="button"
          aria-pressed={view === value}
          data-state={view === value ? "active" : "inactive"}
          className={tabTriggerClasses}
          onClick={() => onChange(value)}
        >
          <Icon aria-hidden className="size-4" />
          {label}
        </button>
      ))}
    </fieldset>
  );
}

// The list: each person on a line, with the people who report to them indented under a rule, so
// a reporting line reads straight down.
function OrgList({ nodes }: { nodes: OrgNode[] }) {
  return (
    <ul className="flex flex-col gap-3">
      {nodes.map((node) => {
        const reports = reportsText(node.directReports);
        return (
          <li key={node.id} className="flex flex-col gap-3">
            <div className="flex flex-col gap-1 sm:flex-row sm:flex-wrap sm:items-center sm:justify-between sm:gap-x-4">
              <UserCell person={node.person} href={node.href} />
              <span className="ps-10 text-xs text-muted-foreground sm:ps-0">
                {[node.department, reports].filter((part) => part !== null).join(" · ")}
              </span>
            </div>
            {node.reports.length === 0 ? null : (
              <div className="ms-4 border-s ps-4">
                <OrgList nodes={node.reports} />
              </div>
            )}
          </li>
        );
      })}
    </ul>
  );
}

// The org chart (10-interface.md section 5, ORG-36): the tree, or a nested list of people; the
// page shows `OrgViewToggle` to switch between the two on every size.
export function OrgChart({
  roots,
  organizationName,
  view,
}: {
  roots: OrgNode[];
  organizationName: string;
  view: OrgView;
}) {
  return view === "tree" ? (
    <OrgChartTree roots={roots} organizationName={organizationName} />
  ) : (
    <Card>
      <OrgList nodes={roots} />
    </Card>
  );
}
