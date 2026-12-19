import type { ChartSeries } from "@/components/shared/chart-types";

/**
 * The two areas of the sign-in activity card (10-interface.md UI-08): people coming in in the
 * success colour and people absent in the danger colour, so the chart reads at a glance. The
 * legend and the tooltip name each series, so colour is never the only way to tell them apart.
 */
export const signInSeries: ChartSeries[] = [
  { key: "count", label: "Sign-ins", color: "success" },
  { key: "absent", label: "Absent", color: "danger" },
];
