"use client";

import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import type { Route } from "next";
import dynamic from "next/dynamic";
import { Skeleton } from "@/components/ui/skeleton";
import type { ChartSpec } from "./chart-types";
import { CardNote, SectionCard } from "./section-card";

// The chart library is loaded on demand, so pages without a chart never download it (PERF).
const ChartView = dynamic(() => import("./chart-view").then((module) => module.ChartView), {
  ssr: false,
  loading: () => <Skeleton className="size-full" />,
});

export type ChartCardProps = {
  title: string;
  /** The Solar icon of what the chart shows, drawn before the title. */
  icon?: SolarIcon;
  /** A short figure at the end of the title row, such as the total. */
  note?: string;
  /**
   * The chart in one or two sentences ("Most requests were approved; 4 are waiting."). It is the
   * chart's text alternative, read by screen readers and not drawn.
   */
  summary: string;
  chart: ChartSpec;
  /** The full screen the chart summarizes, with the link's text (UI-54). */
  link?: { href: Route; label: string };
};

// A chart on a dashboard or summary (10-interface.md section 5): title, a short figure, a hidden text summary, and the
// lazily loaded chart in a responsive container at least 240 px high. The title is an `h2`,
// because these cards sit directly under the page heading (UI-54).
export function ChartCard({ title, icon, note, summary, chart, link }: ChartCardProps) {
  return (
    <SectionCard
      title={title}
      icon={icon}
      action={note === undefined ? undefined : <CardNote>{note}</CardNote>}
      link={link}
    >
      <p className="sr-only">{summary}</p>
      {/* A fixed height: the chart's container sizes itself at 100% of its parent. */}
      <div aria-hidden className="h-60">
        <ChartView spec={chart} />
      </div>
    </SectionCard>
  );
}
