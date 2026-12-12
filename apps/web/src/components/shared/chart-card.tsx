"use client";

import { ArrowRightIcon } from "lucide-react";
import type { Route } from "next";
import dynamic from "next/dynamic";
import Link from "next/link";
import { Card, CardDescription, CardHeader } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import type { ChartSpec } from "./chart-types";

// The chart library is loaded on demand, so pages without a chart never download it (PERF).
const ChartView = dynamic(() => import("./chart-view").then((module) => module.ChartView), {
  ssr: false,
  loading: () => <Skeleton className="size-full" />,
});

export type ChartCardProps = {
  title: string;
  /**
   * The chart in one or two sentences ("Most requests were approved; 4 are waiting."). It is the
   * chart's text alternative, so the figure is never the only way to read it.
   */
  summary: string;
  chart: ChartSpec;
  /** The full screen the chart summarizes, with the link's text (UI-54). */
  link?: { href: Route; label: string };
};

// A chart on a dashboard or summary (10-interface.md section 5): title, a text summary, and the
// lazily loaded chart in a responsive container at least 240 px high. The title is an `h2`,
// because these cards sit directly under the page heading (UI-54).
export function ChartCard({ title, summary, chart, link }: ChartCardProps) {
  return (
    <Card>
      <CardHeader>
        <h2 data-slot="card-title" className="text-base leading-none font-semibold tracking-tight">
          {title}
        </h2>
        <CardDescription>{summary}</CardDescription>
      </CardHeader>
      <div aria-hidden className="px-4 pb-4 md:px-6 md:pb-6">
        {/* A fixed height: the chart's container sizes itself at 100% of its parent. */}
        <div className="h-60">
          <ChartView spec={chart} />
        </div>
      </div>
      {link === undefined ? null : (
        <div className="px-4 pb-4 md:px-6 md:pb-6">
          <Link
            href={link.href}
            className="inline-flex items-center gap-1 rounded-sm text-sm font-medium text-primary outline-none hover:underline focus-visible:ring-2 focus-visible:ring-ring"
          >
            {link.label}
            <ArrowRightIcon aria-hidden className="size-4 rtl:rotate-180" />
          </Link>
        </div>
      )}
    </Card>
  );
}
