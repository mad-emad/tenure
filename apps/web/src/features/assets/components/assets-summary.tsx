"use client";

import { ErrorState } from "@/components/shared/error-state";
import { CardSkeleton } from "@/components/shared/skeletons";
import { StatCard } from "@/components/shared/stat-card";
import { Badge } from "@/components/ui/badge";
import { useGetAssetSummary } from "@/lib/api/generated/assets/assets";
import { assetConditionLabels } from "../labels";

export function AssetsSummary() {
  const query = useGetAssetSummary();

  if (query.isPending) {
    return (
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <CardSkeleton />
        <CardSkeleton />
        <CardSkeleton />
        <CardSkeleton />
      </div>
    );
  }
  if (query.isError) {
    return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  }

  const summary = query.data;
  return (
    <section aria-label="Asset summary" className="flex flex-col gap-3">
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <StatCard caption="Total active assets" value={summary.total} trend="Excludes disposed" />
        <StatCard caption="Available" value={summary.available} />
        <StatCard caption="Assigned" value={summary.assigned} />
        <StatCard
          caption="Unavailable"
          value={summary.unavailable}
          trend="Under maintenance or lost"
        />
      </div>
      <div className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
        <span>By condition:</span>
        {summary.byCondition.map((item) => (
          <Badge key={item.condition} variant="secondary" className="tabular-nums">
            {assetConditionLabels[item.condition]}: {item.count}
          </Badge>
        ))}
      </div>
    </section>
  );
}
