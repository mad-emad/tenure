"use client";

import { useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { CardSkeleton } from "@/components/shared/skeletons";
import { useGetLeaveBalances } from "@/lib/api/generated/leave/leave";
import type { LeavePolicyBalance } from "@/lib/api/generated/model";
import { useSession } from "@/lib/session/session-provider";
import { AdjustBalanceDialog } from "./adjust-balance-dialog";
import { LeaveBalances } from "./leave-balances";
import { LeaveRequestsTable } from "./leave-requests-table";

export function LeaveProfileTab({ employeeId }: { employeeId: string }) {
  const { user, capabilities } = useSession();
  const isSelf = user.employeeId === employeeId;
  const balance = useGetLeaveBalances(employeeId);
  const [editing, setEditing] = useState<LeavePolicyBalance | null>(null);

  return (
    <div className="flex min-w-0 flex-col gap-6">
      <section aria-labelledby="leave-profile-title" className="flex min-w-0 flex-col gap-4">
        <h2 id="leave-profile-title" className="text-lg font-semibold">
          Leave balances
        </h2>
        {balance.isPending ? (
          <CardSkeleton />
        ) : balance.isError ? (
          <ErrorState error={balance.error} onRetry={() => void balance.refetch()} />
        ) : (
          <>
            <LeaveBalances
              policies={balance.data.policies}
              onAdjust={balance.data.canAdjust ? setEditing : undefined}
            />
            {editing && (
              <AdjustBalanceDialog
                id={employeeId}
                row={editing}
                today={balance.data.today}
                onClose={() => setEditing(null)}
              />
            )}
          </>
        )}
      </section>
      {(isSelf || capabilities.isAdmin) && (
        <section aria-labelledby="leave-profile-requests" className="flex min-w-0 flex-col gap-4">
          <h2 id="leave-profile-requests" className="text-lg font-semibold">
            Leave requests
          </h2>
          <LeaveRequestsTable organization={!isSelf} employeeId={isSelf ? undefined : employeeId} />
        </section>
      )}
    </div>
  );
}
