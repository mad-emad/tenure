"use client";

import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import { HistoryIcon } from "@solar-icons/react/linear/history";
import { Tuning2Icon } from "@solar-icons/react/linear/tuning-2";
import { useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { DayGauge } from "@/components/shared/day-gauge";
import { Duration } from "@/components/shared/format";
import { TagDot } from "@/components/shared/tag-dot";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import type { LeavePolicyBalance } from "@/lib/api/generated/model";
import { cn } from "@/lib/utils";
import { BalanceDetailsDialog } from "./balance-details-dialog";

type Figures = NonNullable<LeavePolicyBalance["figures"]>;

// What used the balance, as a strip on the page's colour with equal columns (UI-74), like the
// month's figures on My attendance. A zero recedes.
function UsedFigures({ figures }: { figures: Figures }) {
  const parts = [
    ["Taken", figures.taken],
    ["Booked", figures.booked],
    ["Waiting", figures.waiting],
  ] as const;
  return (
    <dl className="grid grid-cols-3 gap-2 rounded-lg bg-background p-4 text-center">
      {parts.map(([label, value]) => (
        <div className="flex min-w-0 flex-col gap-1" key={label}>
          <dt className="text-xs text-muted-foreground">{label}</dt>
          <dd
            className={cn(
              "truncate text-sm tabular-nums sm:text-base",
              value === 0 ? "text-muted-foreground" : "font-semibold",
            )}
          >
            <Duration days={value} />
          </dd>
        </div>
      ))}
    </dl>
  );
}

// A paid policy: what is left as a gauge, what used it, and the rest behind "Details".
function PolicyCard({
  row,
  figures,
  onDetails,
  onAdjust,
}: {
  row: LeavePolicyBalance;
  figures: Figures;
  onDetails: () => void;
  onAdjust?: (policy: LeavePolicyBalance) => void;
}) {
  const { policy } = row;
  return (
    <Card>
      <div className="flex min-h-6 items-center gap-2">
        <TagDot color={policy.color} />
        <h3 className="min-w-0 truncate text-base font-semibold">{policy.name}</h3>
      </div>
      <DayGauge figures={figures} color={policy.color} />
      <UsedFigures figures={figures} />
      <div className="flex flex-wrap gap-2">
        <Button
          variant="outline"
          className="flex-1"
          aria-label={`Details of ${policy.name}`}
          onClick={onDetails}
        >
          <HistoryIcon aria-hidden />
          Details
        </Button>
        {onAdjust && (
          <Button
            variant="outline"
            className="flex-1"
            aria-label={`Adjust balance for ${policy.name}`}
            onClick={() => onAdjust(row)}
          >
            <Tuning2Icon aria-hidden />
            Adjust balance
          </Button>
        )}
      </div>
    </Card>
  );
}

// A person's balances (LEAVE-34): one card per paid policy, side by side where there is room. A
// policy without a balance has nothing to show here; it is offered in the request form.
export function LeaveBalances({
  policies,
  onAdjust,
}: {
  policies: LeavePolicyBalance[];
  onAdjust?: (policy: LeavePolicyBalance) => void;
}) {
  const [opened, setOpened] = useState<LeavePolicyBalance | null>(null);
  if (policies.length === 0)
    return <EmptyState icon={DocumentTextIcon} title="No leave policies apply to this person." />;
  if (policies.every((row) => row.figures === null))
    return <EmptyState icon={DocumentTextIcon} title="These policies have no balance to track." />;
  return (
    <div className="@container/balances min-w-0">
      <div className="grid h-full grid-cols-1 gap-4 @xl/balances:grid-cols-2">
        {policies.map((row) =>
          row.figures === null ? null : (
            <PolicyCard
              key={row.policy.id}
              row={row}
              figures={row.figures}
              onDetails={() => setOpened(row)}
              onAdjust={onAdjust}
            />
          ),
        )}
      </div>
      {opened?.figures ? (
        <BalanceDetailsDialog
          row={opened}
          figures={opened.figures}
          onClose={() => setOpened(null)}
        />
      ) : null}
    </div>
  );
}
