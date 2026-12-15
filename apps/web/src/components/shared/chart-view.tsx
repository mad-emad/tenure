"use client";

import { useId } from "react";
import {
  Area,
  AreaChart,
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
import { glassSurface } from "@/components/ui/surface";
import { type ChartSpec, chartColor, groupSmallest, sliceColor } from "./chart-types";

const axis = { stroke: "var(--color-muted-foreground)", fontSize: 12, tickLine: false };
// The tooltip is the menus' glass (UI-52), like a dropdown, so it stays readable over the lines:
// recharts puts `glassSurface` on its box, and the inline fill (which recharts would otherwise
// set to white) is the glass made solid, because it sits on lines. Its colours are read from the
// tokens on the tooltip itself (`hsl(var(--foreground))`, not `--color-foreground`, which resolves
// on the page), so they are the glass's in both themes. `wrapperClassName` lands on the box itself;
// the wrapper around it is raised above the plot, which its edge mask paints over it otherwise.
const tooltipStyle = {
  background: "hsl(var(--glass))",
  border: "none",
  padding: "4px 8px",
  color: "hsl(var(--foreground))",
  fontSize: 12,
};

const above = { zIndex: 10 };

const grid = "hsl(var(--border))";

/** The tooltip's title: the category's own title field when the spec names one, else its label. */
function title(spec: ChartSpec, label: unknown): string {
  const key = spec.titleKey;
  const row = spec.data.find((r) => String(r[spec.categoryKey]) === String(label));
  return key !== undefined && row?.[key] !== undefined ? String(row[key]) : String(label);
}

// The area chart, after bklit's: soft areas on monotone-x curves that fade to nothing, dashed
// horizontal lines and no value axis, so it runs from edge to edge of the card like its other
// content, fading a little at both ends. The day labels sit under their points, the first and last flush with the edges; like
// the plot, they run left to right in either direction.
function AreaView({ spec }: { spec: ChartSpec }) {
  const id = useId();
  const still = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  const last = spec.data.length - 1;
  // Every other label, always with the last, so they never crowd.
  const labelled = spec.data
    .map((row, index) => ({ label: String(row[spec.categoryKey]), index }))
    .filter(({ index }) => index % 2 === last % 2);
  return (
    <div className="flex size-full flex-col gap-2">
      <div className="min-h-0 flex-1 [&_.recharts-surface]:mask-x-from-90%">
        <ResponsiveContainer width="100%" height="100%">
          <AreaChart data={spec.data} margin={{ top: 8, right: 0, bottom: 0, left: 0 }}>
            <defs>
              {spec.series.map((series, index) => (
                <linearGradient
                  key={series.key}
                  id={`${id}-${series.key}`}
                  x1="0"
                  y1="0"
                  x2="0"
                  y2="1"
                >
                  <stop
                    offset="0%"
                    stopColor={chartColor(series.color)}
                    stopOpacity={index === 0 ? 0.32 : 0.18}
                  />
                  <stop offset="100%" stopColor={chartColor(series.color)} stopOpacity={0} />
                </linearGradient>
              ))}
            </defs>
            <CartesianGrid vertical={false} stroke={grid} strokeDasharray="4 4" />
            <XAxis dataKey={spec.categoryKey} hide />
            <YAxis hide allowDecimals={false} />
            <Tooltip
              contentStyle={tooltipStyle}
              wrapperClassName={glassSurface}
              wrapperStyle={above}
              labelFormatter={(label) => title(spec, label)}
              cursor={{ stroke: "hsl(var(--muted-foreground))", strokeDasharray: "4 4" }}
            />
            {spec.series.map((series) => (
              <Area
                key={series.key}
                type="monotoneX"
                dataKey={series.key}
                name={series.label}
                stroke={chartColor(series.color)}
                strokeWidth={2}
                fill={`url(#${id}-${series.key})`}
                activeDot={{ r: 4, strokeWidth: 0 }}
                isAnimationActive={!still}
                animationDuration={1100}
                animationEasing="ease-in-out"
              />
            ))}
          </AreaChart>
        </ResponsiveContainer>
      </div>
      <div className="relative h-4 text-xs text-muted-foreground">
        {labelled.map(({ label, index }) => (
          <span
            key={label}
            className="absolute top-0 whitespace-nowrap"
            style={{
              left: `${String(last === 0 ? 0 : (index / last) * 100)}%`,
              translate: index === 0 ? "0" : index === last ? "-100%" : "-50%",
            }}
          >
            {label}
          </span>
        ))}
      </div>
    </div>
  );
}

// The chart library, loaded only by `ChartCard` (10-interface.md section 5, PERF budget).
export function ChartView({ spec }: { spec: ChartSpec }) {
  if (spec.kind === "area") {
    return <AreaView spec={spec} />;
  }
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
          <Tooltip
            contentStyle={tooltipStyle}
            wrapperClassName={glassSurface}
            wrapperStyle={above}
          />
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
        <Tooltip
          contentStyle={tooltipStyle}
          wrapperClassName={glassSurface}
          wrapperStyle={above}
          cursor={{ fill: "var(--color-muted)" }}
        />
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
