"use client";

// oxlint-disable-next-line no-restricted-imports -- the one lazily loaded chart wrapper TOOL-14 allows
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Legend,
  Line,
  LineChart,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { type ChartSpec, chartColor, groupSmallest, sliceColor } from "./chart-types";

const axis = { stroke: "var(--color-muted-foreground)", fontSize: 12, tickLine: false };
const tooltipStyle = {
  background: "var(--color-popover)",
  border: "1px solid var(--color-border)",
  borderRadius: "var(--radius-md)",
  color: "var(--color-popover-foreground)",
  fontSize: 12,
};

// The chart library, loaded only by `ChartCard` (10-interface.md section 5, PERF budget).
export function ChartView({ spec }: { spec: ChartSpec }) {
  if (spec.kind === "donut") {
    const first = spec.series[0];
    if (first === undefined) {
      return null;
    }
    const rows = groupSmallest(spec.data, spec.categoryKey, first.key);
    return (
      <ResponsiveContainer width="100%" height="100%">
        <PieChart>
          <Pie
            data={rows}
            dataKey={first.key}
            nameKey={spec.categoryKey}
            innerRadius="55%"
            outerRadius="80%"
            isAnimationActive={false}
          >
            {rows.map((row, index) => (
              <Cell
                key={String(row[spec.categoryKey])}
                fill={sliceColor(spec, String(row[spec.categoryKey]), index)}
              />
            ))}
          </Pie>
          <Tooltip contentStyle={tooltipStyle} />
          <Legend />
        </PieChart>
      </ResponsiveContainer>
    );
  }
  const Chart = spec.kind === "bar" ? BarChart : LineChart;
  return (
    <ResponsiveContainer width="100%" height="100%">
      <Chart data={spec.data}>
        <CartesianGrid vertical={false} stroke="var(--color-border)" />
        <XAxis dataKey={spec.categoryKey} {...axis} />
        <YAxis {...axis} allowDecimals={false} width={40} />
        <Tooltip contentStyle={tooltipStyle} cursor={{ fill: "var(--color-muted)" }} />
        {spec.series.length > 1 ? <Legend /> : null}
        {spec.series.map((series) =>
          spec.kind === "bar" ? (
            <Bar
              key={series.key}
              dataKey={series.key}
              name={series.label}
              fill={chartColor(series.color)}
              radius={[4, 4, 0, 0]}
              isAnimationActive={false}
            />
          ) : (
            <Line
              key={series.key}
              dataKey={series.key}
              name={series.label}
              stroke={chartColor(series.color)}
              strokeWidth={2}
              dot={false}
              isAnimationActive={false}
            />
          ),
        )}
      </Chart>
    </ResponsiveContainer>
  );
}
