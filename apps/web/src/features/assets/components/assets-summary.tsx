"use client";

import { ErrorState } from "@/components/shared/error-state";
import { FigureStrip } from "@/components/shared/figure-strip";
import { useGetAssetSummary } from "@/lib/api/generated/assets/assets";
import type { AssetStatus } from "@/lib/api/generated/model";
import { assetConditionLabels } from "../labels";

// What the organization owns, in one band above the list: how many there are, how many are with
// someone and how many are free. "Assigned" and "Available" narrow the list to that status, and
// a second press shows everything again.
export function AssetsSummary({
  status,
  onStatus,
}: {
  status: AssetStatus | null;
  onStatus: (status: AssetStatus | null) => void;
}) {
  const query = useGetAssetSummary();
  if (query.isError) {
    return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  }
  const summary = query.data;
  const toggle = (value: AssetStatus) => () => onStatus(status === value ? null : value);
  return (
    <section aria-label="Asset summary" className="flex flex-col gap-3">
      <FigureStrip
        label="Assets by status"
        figures={[
          { label: "In use or ready", value: summary?.total, note: "without disposed" },
          {
            label: "Assigned",
            value: summary?.assigned,
            onPress: toggle("assigned"),
            pressed: status === "assigned",
          },
          {
            label: "Available",
            value: summary?.available,
            onPress: toggle("available"),
            pressed: status === "available",
          },
          { label: "Unavailable", value: summary?.unavailable, note: "in repair or lost" },
        ]}
      />
      {summary === undefined ? null : (
        <dl className="flex flex-wrap items-center gap-x-4 gap-y-1 text-sm">
          <dt className="text-muted-foreground">Condition</dt>
          {summary.byCondition.map((item) => (
            <dd key={item.condition} className="flex items-baseline gap-1.5">
              <span className="font-medium tabular-nums">{item.count}</span>
              <span className="text-muted-foreground">{assetConditionLabels[item.condition]}</span>
            </dd>
          ))}
        </dl>
      )}
    </section>
  );
}
