"use client";

import { useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { CardSkeleton } from "@/components/shared/skeletons";
import { Button } from "@/components/ui/button";
import { useGetMyLeaveBalances } from "@/lib/api/generated/leave/leave";
import { LeaveBalances } from "./leave-balances";
import { LeaveRequestDialog } from "./leave-request-dialog";
import { LeaveRequestsTable } from "./leave-requests-table";

export function MyLeavePage() {
  const balances = useGetMyLeaveBalances();
  const [requesting, setRequesting] = useState(false);
  const data = balances.data;
  return (
    <Page variant="wide">
      <PageHeader
        title="My leave"
        actions={
          data && data.policies.length > 0 ? (
            <Button onClick={() => setRequesting(true)}>Request leave</Button>
          ) : undefined
        }
      />
      <section aria-labelledby="my-leave-balances" className="flex min-w-0 flex-col gap-3">
        <h2 id="my-leave-balances" className="text-lg font-semibold">
          Balances
        </h2>
        {balances.isPending ? (
          <CardSkeleton />
        ) : balances.isError ? (
          <ErrorState error={balances.error} onRetry={() => void balances.refetch()} />
        ) : (
          <LeaveBalances policies={balances.data.policies} />
        )}
      </section>
      <section aria-labelledby="my-leave-requests" className="flex min-w-0 flex-col gap-3">
        <h2 id="my-leave-requests" className="text-lg font-semibold">
          My requests
        </h2>
        <LeaveRequestsTable />
      </section>
      {requesting && data && (
        <LeaveRequestDialog
          today={data.today}
          policies={data.policies}
          onClose={() => setRequesting(false)}
        />
      )}
    </Page>
  );
}
