"use client";

import { DateText } from "@/components/shared/format";
import { TagDot } from "@/components/shared/tag-dot";
import { Skeleton } from "@/components/ui/skeleton";
import { useGetMyShift } from "@/lib/api/generated/attendance/attendance";
import { ErrorState } from "@/components/shared/error-state";

// The person's shift history and the holidays that apply to them (SHF-07, SHF-26, SHF-35).
export function MyShift() {
  const shift = useGetMyShift();
  if (shift.isPending) {
    return <Skeleton className="h-24 w-full" />;
  }
  if (shift.isError) {
    return <ErrorState error={shift.error} onRetry={() => void shift.refetch()} />;
  }
  const { history, holidays } = shift.data;
  return (
    <div className="grid gap-6 md:grid-cols-2">
      <div className="flex flex-col gap-2">
        <h3 className="font-medium">Shift history</h3>
        {history.length === 0 ? (
          <p className="text-sm text-muted-foreground">No shift yet.</p>
        ) : (
          <ol className="flex flex-col gap-2 text-sm">
            {history.toReversed().map((p) => (
              <li key={p.id} className="flex flex-wrap items-center gap-2">
                <TagDot color={p.color} />
                <span className="font-medium">{p.shiftName}</span>
                <span className="text-muted-foreground">
                  <DateText value={p.startsOn} /> to{" "}
                  {p.endsOn === null ? "ongoing" : <DateText value={p.endsOn} />}
                  {p.isCurrent ? ", current" : null}
                </span>
              </li>
            ))}
          </ol>
        )}
      </div>
      <div className="flex flex-col gap-2">
        <h3 className="font-medium">Holidays</h3>
        {holidays.length === 0 ? (
          <p className="text-sm text-muted-foreground">No holidays this year or next.</p>
        ) : (
          <ul className="flex flex-col gap-2 text-sm">
            {holidays.map((h) => (
              <li key={h.date} className="flex justify-between gap-4">
                <span>{h.name}</span>
                <span className="text-muted-foreground">
                  <DateText value={h.date} />
                </span>
              </li>
            ))}
          </ul>
        )}
      </div>
    </div>
  );
}
