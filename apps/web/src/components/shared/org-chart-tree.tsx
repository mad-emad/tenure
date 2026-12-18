"use client";

import Link from "next/link";
import { type ReactNode, useCallback, useState } from "react";
import { type CustomNodeElementProps, type RawNodeDatum, Tree } from "react-d3-tree";
import { initialsOf } from "./avatar";
import { fitLine, type OrgNode, reportsText } from "./org-chart-types";

const card = { width: 240, height: 88 };
const picture = 40;
const textStart = -card.width / 2 + 12 + picture + 12;
// About as many characters as fit beside the picture, at 14 px and at 12 px.
const nameLength = 22;
const lineLength = 27;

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

// The picture as a clipped SVG image, or the initials on a `muted` disc.
function NodePicture({ node }: { node: OrgNode }) {
  const { displayName, pictureUrl } = node.person;
  const x = -card.width / 2 + 12;
  const clipId = `org-picture-${node.id}`;
  return (
    <g aria-hidden>
      <clipPath id={clipId}>
        <circle cx={x + picture / 2} cy={0} r={picture / 2} />
      </clipPath>
      <circle cx={x + picture / 2} cy={0} r={picture / 2} className="fill-muted stroke-none" />
      {pictureUrl === null ? (
        <text
          x={x + picture / 2}
          y={0}
          textAnchor="middle"
          dominantBaseline="central"
          className="fill-muted-foreground stroke-none text-sm font-medium"
        >
          {initialsOf(displayName)}
        </text>
      ) : (
        <image
          href={pictureUrl}
          x={x}
          y={-picture / 2}
          width={picture}
          height={picture}
          preserveAspectRatio="xMidYMid slice"
          clipPath={`url(#${clipId})`}
        />
      )}
    </g>
  );
}

// One person on the tree: the picture, the name, the job title, then the department and how
// many people report to them. The card is drawn with SVG shapes and text, never with HTML inside
// a `foreignObject`: Safari on the iPhone places such HTML without the tree's pan and zoom, so
// the cards land in one corner and the branches look empty. The whole card opens the profile.
function NodeCard({ node }: { node: OrgNode }) {
  const { displayName, secondary } = node.person;
  const third = [node.department, reportsText(node.directReports)]
    .filter((part) => part !== null)
    .join(" · ");
  const lines = [secondary ?? "", third].filter((line) => line !== "");
  // The name is 20 px tall and each further line 16 px; together they sit centred on the card.
  const top = -(20 + lines.length * 16) / 2;
  const body: ReactNode = (
    <>
      <title>{[displayName, ...lines].join(", ")}</title>
      <rect
        x={-card.width / 2}
        y={-card.height / 2}
        width={card.width}
        height={card.height}
        rx={8}
        className="fill-background stroke-transparent transition-colors duration-150 ease-out group-hover:fill-accent group-focus-visible:stroke-ring"
      />
      <NodePicture node={node} />
      <text
        x={textStart}
        y={top + 10}
        dominantBaseline="central"
        className="fill-foreground stroke-none text-sm font-medium"
      >
        {fitLine(displayName, nameLength)}
      </text>
      {lines.map((line, position) => (
        <text
          key={line}
          x={textStart}
          y={top + 20 + position * 16 + 8}
          dominantBaseline="central"
          className="fill-muted-foreground stroke-none text-xs"
        >
          {fitLine(line, lineLength)}
        </text>
      ))}
    </>
  );
  return node.href === undefined ? (
    <g className="group">{body}</g>
  ) : (
    <Link href={node.href} className="group outline-none">
      {body}
    </Link>
  );
}

// The Organization's name, from which several roots hang.
function RootPill({ name }: { name: string }) {
  const label = fitLine(name, 24);
  const width = Math.min(card.width, label.length * 9 + 32);
  return (
    <g>
      <rect
        x={-width / 2}
        y={-18}
        width={width}
        height={36}
        rx={18}
        className="fill-primary stroke-none"
      />
      <text
        x={0}
        y={0}
        textAnchor="middle"
        dominantBaseline="central"
        className="fill-primary-foreground stroke-none text-sm font-semibold"
      >
        {label}
      </text>
    </g>
  );
}

// The org chart's tree (ORG-36): the tree library, loaded only by `OrgChart`. Several roots hang
// from the Organization's name. On a narrow screen it opens zoomed out, so more than one card of
// a branch is in view.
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
    return node === undefined ? <RootPill name={organizationName} /> : <NodeCard node={node} />;
  };
  return (
    <div
      ref={measure}
      className="h-canvas min-h-96 w-full touch-none overflow-hidden rounded-xl bg-card [&_.rd3t-link]:stroke-border"
    >
      {width === 0 ? null : (
        <Tree
          data={data}
          orientation="vertical"
          pathFunc="step"
          translate={{ x: width / 2, y: 64 }}
          zoom={width < 640 ? 0.7 : 1}
          scaleExtent={{ min: 0.2, max: 1.5 }}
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
