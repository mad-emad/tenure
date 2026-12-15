import type { Route } from "next";
import type { ReactNode } from "react";
import { Card } from "@/components/ui/card";
import { MoreLink } from "./section-card";

export type StatCardProps = {
  caption: string;
  /** The figure, already formatted (`Money`, `Duration`, a count). */
  value: ReactNode;
  /** The optional trend line under the figure: "3 more than last month". */
  trend?: ReactNode;
  /** Where the figure comes from, with the link's text. */
  link?: { href: Route; label: string };
};

// A single figure on a dashboard (10-interface.md section 5): caption, value, optional trend
// line and link. The caption is the card's `h2` title (UI-54).
export function StatCard({ caption, value, trend, link }: StatCardProps) {
  return (
    <Card className="gap-2">
      <h2 className="text-sm font-normal text-muted-foreground">{caption}</h2>
      <p className="text-2xl font-semibold tabular-nums">{value}</p>
      {trend === undefined ? null : <p className="text-xs text-muted-foreground">{trend}</p>}
      {link === undefined ? null : <MoreLink {...link} />}
    </Card>
  );
}
