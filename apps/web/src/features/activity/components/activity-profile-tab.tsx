"use client";
import { ArrowRightIcon } from "@solar-icons/react/linear/arrow-right";
import { ArrowLeftIcon } from "@solar-icons/react/linear/arrow-left";
import { useState } from "react";
import { CardSkeleton } from "@/components/shared/skeletons";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { Button } from "@/components/ui/button";
import { HistoryIcon } from "@solar-icons/react/linear/history";
import { useListActivity } from "@/lib/api/generated/activity/activity";
import { ActivityEntry } from "./activity-entry";

export function ActivityProfileTab({ employeeId }: { employeeId: string }) {
  return <RecordHistory key={employeeId} entityId={employeeId} entityType="Employee" />;
}

function RecordHistory({ entityId, entityType }: { entityId: string; entityType: string }) {
  const [page, setPage] = useState(1);
  const query = useListActivity({ entityId, entityType, page, pageSize: 50 });
  if (query.isPending) return <CardSkeleton />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  const { items, total, pageSize } = query.data;
  if (total === 0) return <EmptyState icon={HistoryIcon} title="No changes recorded yet." />;
  return (
    <div className="grid min-w-0 gap-4">
      <ol className="divide-y">
        {items.map((event) => (
          <li key={event.id} className="py-3">
            <ActivityEntry event={event} />
          </li>
        ))}
      </ol>
      {total > pageSize || page > 1 ? (
        <div className="flex items-center gap-3">
          <Button variant="outline" disabled={page === 1} onClick={() => setPage(page - 1)}>
            <ArrowLeftIcon aria-hidden className="rtl:rotate-180" />
            Previous
          </Button>
          <span>Page {page}</span>
          <Button
            variant="outline"
            disabled={page * pageSize >= total}
            onClick={() => setPage(page + 1)}
          >
            <ArrowRightIcon aria-hidden className="rtl:rotate-180" />
            Next
          </Button>
        </div>
      ) : null}
    </div>
  );
}
