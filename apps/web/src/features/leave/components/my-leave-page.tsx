"use client";

import { CalendarAddIcon } from "@solar-icons/react/linear/calendar-add";
import { useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSection } from "@/components/shared/section-card";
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
    <Page>
      <PageHeader
        title="My leave"
        description="Your balances and your leave requests."
        actions={
          data && data.policies.length > 0 ? (
            <Button onClick={() => setRequesting(true)}>
              <CalendarAddIcon aria-hidden />
              Request leave
            </Button>
          ) : undefined
        }
      />
      <PageSection title="Balances" description="What you can book now under each policy.">
        {balances.isPending ? (
          <CardSkeleton />
        ) : balances.isError ? (
          <ErrorState error={balances.error} onRetry={() => void balances.refetch()} />
        ) : (
          <LeaveBalances policies={balances.data.policies} />
        )}
      </PageSection>
      <PageSection title="My requests" description="Every request you sent, newest first.">
        <LeaveRequestsTable />
      </PageSection>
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
