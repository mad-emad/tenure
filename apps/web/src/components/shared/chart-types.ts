// The data a `ChartCard` draws, kept apart from the lazily loaded chart library so a page can
// describe its chart without loading it.

/** Charts read only the chart tokens and the status tokens (10-interface.md UI-08). */
export type ChartColor =
  | "chart-1"
  | "chart-2"
  | "chart-3"
  | "chart-4"
  | "chart-5"
  | "chart-6"
  | "chart-7"
  | "chart-8"
  | "foreground"
  | "muted-foreground"
  | "success"
  | "warning"
  | "danger"
  | "info"
  | "neutral";

/** @public */
export type ChartSeries = { key: string; label: string; color: ChartColor };

export type ChartSpec = {
  /**
   * `bar` and `line` draw each series over the categories; `area` draws them as soft areas edge
   * to edge, with the legend in the card's title row; `donut` draws the first series.
   */
  kind: "bar" | "line" | "area" | "donut";
  data: Record<string, string | number>[];
  /** The field holding each category's label (a month, a status, a department). */
  categoryKey: string;
  /** For `area`: the field holding each category's tooltip title, when it says more than the label. */
  titleKey?: string;
  series: ChartSeries[];
  /** For `donut`: each slice's colour, by category, when the slices are statuses. */
  sliceColors?: Record<string, ChartColor>;
};

const statusTones = new Set<ChartColor>(["success", "warning", "danger", "info", "neutral"]);

/**
 * The CSS colour of a chart token or a status tone (`-foreground`, UI-08). It reads the raw HSL
 * tokens: the `--color-*` names exist only inside Tailwind's `@theme inline`, so the browser never
 * sees them.
 */
export function chartColor(color: ChartColor): string {
  return statusTones.has(color) ? `hsl(var(--${color}-foreground))` : `hsl(var(--${color}))`;
}

const sliceOrder: ChartColor[] = [
  "chart-1",
  "chart-2",
  "chart-3",
  "chart-4",
  "chart-5",
  "chart-6",
  "chart-7",
];

/**
 * At most eight series or slices: past eight, the smallest are summed into "Other" in `chart-8`
 * (UI-08). Returns the rows unchanged when they fit.
 */
export function groupSmallest(
  rows: Record<string, string | number>[],
  categoryKey: string,
  valueKey: string,
): Record<string, string | number>[] {
  if (rows.length <= 8) {
    return rows;
  }
  const value = (row: Record<string, string | number>) => Number(row[valueKey] ?? 0);
  const sorted = rows.toSorted((a, b) => value(b) - value(a));
  const other = sorted.slice(7).reduce((sum, row) => sum + value(row), 0);
  return [...sorted.slice(0, 7), { [categoryKey]: "Other", [valueKey]: other }];
}

/** The colour of the slice at `index`: its status colour, else the chart tokens in order. */
export function sliceColor(spec: ChartSpec, category: string, index: number): string {
  const named = spec.sliceColors?.[category];
  if (named !== undefined) {
    return chartColor(named);
  }
  return chartColor(category === "Other" ? "chart-8" : (sliceOrder[index] ?? "chart-8"));
}
