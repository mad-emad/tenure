import { TagDot } from "@/components/shared/tag-dot";
import type { CurrentShiftResponse } from "@/lib/api/generated/model";
import { shortTime, workingDaysText } from "../attendance-display";

/** "Day shift · 09:00–17:00 · Mon–Fri", or a note when no shift is in force (SHF-21). */
export function ShiftLine({ shift }: { shift: CurrentShiftResponse | null }) {
  if (shift === null) {
    return <p className="text-sm text-muted-foreground">No shift is in force.</p>;
  }
  return (
    <p className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
      <TagDot color={shift.color} />
      <span className="font-medium text-foreground">{shift.name}</span>
      <span className="tabular-nums">
        {shortTime(shift.startTime)}–{shortTime(shift.endTime)}
      </span>
      <span>{workingDaysText(shift.workingDays)}</span>
    </p>
  );
}
