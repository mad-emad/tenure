import { StatCard } from "@/components/shared/stat-card";
import { Duration } from "@/components/shared/format";
import type { AttendanceSummary } from "@/lib/api/generated/model";
import { formatCount } from "@/lib/format";
import { percentageText } from "../attendance-display";

// The summary of ATT-30 to ATT-32: the percentage, the day counts and the hours. The API counts
// everything; this only lays it out.
export function SummaryCards({ summary }: { summary: AttendanceSummary }) {
  const leaveDays = summary.leave + summary.halfDayLeave;
  return (
    <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
      <StatCard
        caption="Attendance"
        value={percentageText(summary.percentage)}
        trend={`${formatCount(summary.attended, "day", "days")} of ${String(summary.expected)} expected`}
      />
      <StatCard
        caption="Present"
        value={summary.present}
        trend={`${formatCount(summary.halfDay, "half day", "half days")}, ${formatCount(summary.incomplete, "incomplete", "incomplete")}`}
      />
      <StatCard
        caption="Absent"
        value={summary.absent}
        trend={`${formatCount(leaveDays, "leave day", "leave days")}, ${formatCount(summary.holiday, "holiday", "holidays")}`}
      />
      <StatCard
        caption="Hours worked"
        value={<Duration minutes={summary.totalWorkedMinutes} />}
        trend={
          <>
            Average <Duration minutes={summary.averageWorkedMinutes} /> a day
          </>
        }
      />
    </div>
  );
}
