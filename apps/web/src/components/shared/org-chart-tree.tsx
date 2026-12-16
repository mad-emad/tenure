"use client";

import Link from "next/link";
import { useCallback, useState } from "react";
import { type CustomNodeElementProps, type RawNodeDatum, Tree } from "react-d3-tree";
import { linkClasses } from "@/components/ui/focus";
import { cn } from "@/lib/utils";
import { type OrgNode, reportsText } from "./org-chart-types";
import { Avatar } from "./avatar";

const card = { width: 240, height: 88 };

function toDatum(node: OrgNode): RawNodeDatum {
  return { name: node.id, children: node.reports.map(toDatum) };
}

function index(nodes: OrgNode[], into = new Map<string, OrgNode>()): Map<string, OrgNode> {
  for (const node of nodes) {
    into.set(node.id, node);
    index(node.reports, into);
  }
  return into;
}

// One person on the tree: the picture, the name, the job title, then the department and how
// many people report to them. The whole card opens the profile through the name's link.
function NodeCard({ node }: { node: OrgNode }) {
  const reports = reportsText(node.directReports);
  const { displayName, pictureUrl, secondary } = node.person;
  return (
    <div className="relative flex h-full items-center gap-3 rounded-lg bg-background p-3 transition-colors duration-150 ease-out hover:bg-accent">
      <Avatar name={displayName} pictureUrl={pictureUrl} size={40} decorative />
      <div className="flex min-w-0 flex-col text-xs text-muted-foreground">
        {node.href === undefined ? (
          <span className="truncate text-sm font-medium text-foreground">{displayName}</span>
        ) : (
          <Link
            href={node.href}
            className={cn(
              linkClasses,
              "truncate text-sm text-foreground after:absolute after:inset-0",
            )}
          >
            {displayName}
          </Link>
        )}
        {secondary ? <span className="truncate">{secondary}</span> : null}
        <span className="truncate">
          {[node.department, reports].filter((part) => part !== null).join(" · ")}
        </span>
      </div>
    </div>
  );
}

// The org chart's tree, from `md` up (ORG-36): the tree library, loaded only by `OrgChart`.
// Several roots hang from the Organization's name.
export function OrgChartTree({
  roots,
  organizationName,
}: {
  roots: OrgNode[];
  organizationName: string;
}) {
  const [width, setWidth] = useState(0);
  // The tree is centred on the container's width, so it is fitted again whenever the container
  // resizes (a window resize, the sidebar opening), not only on the first render.
  const measure = useCallback((element: HTMLDivElement | null) => {
    if (element === null) {
      return undefined;
    }
    setWidth(element.clientWidth);
    const observer = new ResizeObserver(() => setWidth(element.clientWidth));
    observer.observe(element);
    return () => observer.disconnect();
  }, []);
  const byId = index(roots);
  const data: RawNodeDatum = { name: "", children: roots.map(toDatum) };
  const renderNode = ({ nodeDatum }: CustomNodeElementProps) => {
    const node = byId.get(nodeDatum.name);
    return (
      <foreignObject
        x={-card.width / 2}
        y={-card.height / 2}
        width={card.width}
        height={card.height}
      >
        {node === undefined ? (
          <div className="flex h-full items-center justify-center">
            <span className="max-w-full truncate rounded-full bg-primary px-4 py-2 text-sm font-semibold text-primary-foreground">
              {organizationName}
            </span>
          </div>
        ) : (
          <NodeCard node={node} />
        )}
      </foreignObject>
    );
  };
  return (
    <div
      ref={measure}
      className="h-canvas min-h-96 w-full overflow-hidden rounded-xl bg-card [&_.rd3t-link]:stroke-border"
    >
      {width === 0 ? null : (
        <Tree
          data={data}
          orientation="vertical"
          pathFunc="step"
          translate={{ x: width / 2, y: 64 }}
          nodeSize={{ x: card.width + 24, y: card.height + 48 }}
          separation={{ siblings: 1, nonSiblings: 1.1 }}
          renderCustomNodeElement={renderNode}
          collapsible={false}
          zoomable
        />
      )}
    </div>
  );
}
