"use client";

import { ListIcon } from "@solar-icons/react/linear/list";
import { StructureIcon } from "@solar-icons/react/linear/structure";
import dynamic from "next/dynamic";
import { useState } from "react";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { useIsMobile } from "@/components/ui/use-is-mobile";
import { type OrgNode, reportsText } from "./org-chart-types";
import { UserCell } from "./user-cell";

// The tree library is loaded on demand, only when the tree is shown (PERF).
const OrgChartTree = dynamic(
  () => import("./org-chart-tree").then((module) => module.OrgChartTree),
  {
    ssr: false,
    loading: () => <Skeleton className="h-canvas min-h-96 w-full" />,
  },
);

function OrgList({ nodes }: { nodes: OrgNode[] }) {
  return (
    <ul className="flex flex-col gap-2">
      {nodes.map((node) => {
        const reports = reportsText(node.directReports);
        return (
          <li key={node.id} className="flex flex-col gap-2">
            <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
              <UserCell person={node.person} href={node.href} />
              <span className="text-xs text-muted-foreground">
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

// The org chart (10-interface.md section 5, ORG-36): the tree from `md` up and a nested list of
// people below `md`, with a toggle between the two on every size.
export function OrgChart({
  roots,
  organizationName,
}: {
  roots: OrgNode[];
  organizationName: string;
}) {
  const isMobile = useIsMobile();
  const [chosen, setChosen] = useState<"tree" | "list" | null>(null);
  const view = chosen ?? (isMobile ? "list" : "tree");
  return (
    <div className="flex flex-col gap-4">
      <div className="flex gap-1 self-end rounded-md bg-muted p-1" data-print="hide">
        {(["tree", "list"] as const).map((option) => (
          <Button
            key={option}
            variant={view === option ? "outline" : "ghost"}
            aria-pressed={view === option}
            onClick={() => setChosen(option)}
          >
            {option === "tree" ? <StructureIcon aria-hidden /> : <ListIcon aria-hidden />}
            {option === "tree" ? "Tree" : "List"}
          </Button>
        ))}
      </div>
      {view === "tree" ? (
        <OrgChartTree roots={roots} organizationName={organizationName} />
      ) : (
        <OrgList nodes={roots} />
      )}
    </div>
  );
}
