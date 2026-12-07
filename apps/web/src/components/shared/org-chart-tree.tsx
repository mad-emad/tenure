"use client";

import Link from "next/link";
import { useCallback, useState } from "react";
import { type CustomNodeElementProps, type RawNodeDatum, Tree } from "react-d3-tree";
import { type OrgNode, reportsText } from "./org-chart-types";
import { UserCell } from "./user-cell";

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

function NodeCard({ node }: { node: OrgNode }) {
  const reports = reportsText(node.directReports);
  return (
    <div className="flex h-full flex-col justify-center gap-1 rounded-lg border bg-card p-3 text-card-foreground shadow-card">
      <UserCell person={node.person} size="sm" />
      <p className="truncate text-xs text-muted-foreground">
        {[node.department, reports].filter((part) => part !== null).join(" · ")}
      </p>
      {node.href === undefined ? null : (
        <Link href={node.href} className="sr-only focus:not-sr-only">
          Open profile
        </Link>
      )}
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
          <div className="flex h-full items-center justify-center text-sm font-semibold">
            {organizationName}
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
      className="h-[70dvh] min-h-96 w-full overflow-hidden rounded-lg border bg-muted/30 [&_.rd3t-link]:stroke-border"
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
