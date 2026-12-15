"use client";

import { CalendarAddIcon } from "@solar-icons/react/linear/calendar-add";
import { useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { useGetMyLeaveBalances, useListMyLeaveRequests } from "@/lib/api/generated/leave/leave";
import { LeaveBalances } from "./leave-balances";
import { LeaveRequestDialog } from "./leave-request-dialog";
import { LeaveYearCard } from "./leave-year-card";
import { MyRequestsCard } from "./my-requests-card";

// My leave (LEAVE-80, 10-interface.md UI-77), on the grid of My attendance: what is left under
// each policy with the person's requests beside it, then the year across the full width.
export function MyLeavePage() {
  const balances = useGetMyLeaveBalances();
  // The year draws the latest hundred by date, the most one request answers.
  const requests = useListMyLeaveRequests({ page: 1, pageSize: 100, sort: "-firstDay" });
  const [requesting, setRequesting] = useState(false);
  const [highlighted, setHighlighted] = useState<string | null>(null);

  if (balances.isPending) {
    return (
      <Page busy>
        <PageHeader title="My leave" />
        <LeaveSkeleton />
      </Page>
    );
  }
  if (balances.isError) {
    return (
      <Page>
        <PageHeader title="My leave" />
        <ErrorState variant="page" error={balances.error} onRetry={() => void balances.refetch()} />
      </Page>
    );
  }

  const { policies, today } = balances.data;
  return (
    <Page>
      <PageHeader
        title="My leave"
        actions={
          policies.length > 0 ? (
            <Button onClick={() => setRequesting(true)}>
              <CalendarAddIcon aria-hidden />
              Request leave
            </Button>
          ) : undefined
        }
      />
      <div className="grid grid-cols-1 gap-4 xl:grid-cols-3">
        <div className="grid min-w-0 xl:col-span-2">
          <LeaveBalances policies={policies} />
        </div>
        <div className="grid min-w-0">
          <MyRequestsCard onHighlight={setHighlighted} />
        </div>
        <div className="min-w-0 xl:col-span-3">
          {requests.isPending ? (
            <Skeleton aria-hidden className="h-96 w-full rounded-xl" />
          ) : requests.isError ? (
            <ErrorState error={requests.error} onRetry={() => void requests.refetch()} />
          ) : (
            <LeaveYearCard today={today} requests={requests.data.items} highlighted={highlighted} />
          )}
        </div>
      </div>
      {requesting && (
        <LeaveRequestDialog
          today={today}
          policies={policies}
          onClose={() => setRequesting(false)}
        />
      )}
    </Page>
  );
}

// The page's shape while the balances load: two balances, the year and the requests.
function LeaveSkeleton() {
  return (
    <div aria-hidden className="grid grid-cols-1 gap-4 xl:grid-cols-3">
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:col-span-2">
        <Skeleton className="h-96 w-full rounded-xl" />
        <Skeleton className="h-96 w-full rounded-xl" />
      </div>
      <Skeleton className="h-96 w-full rounded-xl" />
      <Skeleton className="h-96 w-full rounded-xl xl:col-span-3" />
    </div>
  );
}
