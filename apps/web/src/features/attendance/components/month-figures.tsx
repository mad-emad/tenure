import type { AttendanceSummary } from "@/lib/api/generated/model";
import { formatHours } from "@/lib/format";
import { percentageText } from "../attendance-display";

// The month's figures (ATT-30 to ATT-32) as a strip at the head of the card: a panel on the
// page's colour with 16 px padding (UI-74), its figures in equal columns, each a label over a
// value and all starting on their column's start edge. Two to a row in a narrow card, one row
// from a roomy one. The API counted every figure; this only lays them out.
export function MonthFigures({ summary }: { summary: AttendanceSummary }) {
  const figures = [
    { label: "Attendance", value: percentageText(summary.percentage) },
    {
      label: "Days attended",
      value: `${String(summary.attended)} of ${String(summary.expected)}`,
    },
    { label: "Worked", value: formatHours(summary.totalWorkedMinutes) },
    { label: "Daily average", value: formatHours(summary.averageWorkedMinutes) },
    ...(summary.holidaysWorked > 0
      ? [{ label: "Holidays worked", value: String(summary.holidaysWorked) }]
      : []),
  ];
  return (
    <dl
      aria-label="Month summary"
      className="grid grid-cols-2 gap-4 rounded-lg bg-background p-4 @lg/month:auto-cols-fr @lg/month:grid-flow-col @lg/month:grid-cols-none"
    >
      {figures.map((figure) => (
        <div key={figure.label} className="flex min-w-0 flex-col gap-1">
          <dt className="text-xs text-muted-foreground">{figure.label}</dt>
          <dd className="truncate text-lg font-semibold tabular-nums">{figure.value}</dd>
        </div>
      ))}
    </dl>
  );
}
