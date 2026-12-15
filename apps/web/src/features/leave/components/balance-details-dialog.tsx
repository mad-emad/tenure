"use client";

import Link from "next/link";
import { DateText, Duration } from "@/components/shared/format";
import { CardSection, RowList, rowClasses } from "@/components/shared/section-card";
import { linkClasses } from "@/components/ui/focus";
import { ResponsiveDialog } from "@/components/ui/responsive-dialog";
import type { LeaveHistoryLine, LeavePolicyBalance } from "@/lib/api/generated/model";
import { formatDays } from "@/lib/format";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";

type Figures = NonNullable<LeavePolicyBalance["figures"]>;

const historyNames = {
  reset: "Yearly reset",
  grant: "Grant",
  adjustment: "Balance adjustment",
  leaveDay: "Leave taken",
};

// The sum behind "available" (LEAVE-34), read from top to bottom; a part that is zero and only
// explains itself (nothing carried forward or adjusted, nothing next year) is left out.
function Sum({ figures }: { figures: Figures }) {
  const lines: { label: string; days: number; total?: boolean; optional?: boolean }[] = [
    { label: "Carried forward", days: figures.carriedForward, optional: true },
    { label: "Granted", days: figures.granted },
    { label: "Adjusted", days: figures.adjusted, optional: true },
    { label: "Taken", days: figures.taken },
    { label: "Balance", days: figures.balance, total: true },
    { label: "Booked", days: figures.booked },
    { label: "Waiting", days: figures.waiting },
    { label: "Available now", days: figures.availableNow, total: true },
    { label: "Booked next year", days: figures.nextYearBooked, optional: true },
    { label: "Waiting next year", days: figures.nextYearWaiting, optional: true },
  ];
  return (
    <RowList as="dl">
      {lines
        .filter((line) => line.optional !== true || line.days !== 0)
        .map((line) => (
          <div key={line.label} className={rowClasses}>
            <dt className={line.total === true ? "font-semibold" : "text-muted-foreground"}>
              {line.label}
            </dt>
            <dd className={cn(line.total === true && "font-semibold")}>
              <Duration days={line.days} />
            </dd>
          </div>
        ))}
    </RowList>
  );
}

/** "25 days per leave year, granted yearly. Resets each January (up to 5 days carry forward)." */
function entitlementText(policy: LeavePolicyBalance["policy"]): string {
  const grant = `${formatDays(policy.entitlementDays ?? 0)} per leave year, granted ${policy.accrualFrequency ?? "yearly"}.`;
  if (policy.resetFrequency !== "yearly") {
    return `${grant} Balance carries over.`;
  }
  return policy.carryForwardDays === null
    ? `${grant} Resets each January.`
    : `${grant} Resets each January (up to ${formatDays(policy.carryForwardDays)} carry forward).`;
}

// The balance's ledger: one line per change, the balance after it beside it.
function History({ rows }: { rows: LeaveHistoryLine[] }) {
  if (rows.length === 0) {
    return <p className="text-sm text-muted-foreground">No balance activity.</p>;
  }
  return (
    <RowList as="ol">
      {rows.map((row) => (
        <li key={`${row.date}-${row.kind}-${row.requestId ?? ""}`} className={rowClasses}>
          <span className="flex min-w-0 flex-col">
            {row.requestId ? (
              <Link href={routes.leaveRequest(row.requestId)} className={linkClasses}>
                {historyNames[row.kind]}
              </Link>
            ) : (
              <span className="font-medium">{historyNames[row.kind]}</span>
            )}
            <span className="text-xs break-words text-muted-foreground">
              <DateText value={row.date} />
              {row.note ? ` · ${row.note}` : null}
            </span>
          </span>
          <span className="flex shrink-0 flex-col items-end">
            <span className="font-medium">
              <Duration days={row.amount} />
            </span>
            <span className="text-xs text-muted-foreground">
              Balance <Duration days={row.balance} />
            </span>
          </span>
        </li>
      ))}
    </RowList>
  );
}

// Everything behind one policy's card (LEAVE-34, LEAVE-80): how it grants, the sum of this year
// and the history.
export function BalanceDetailsDialog({
  row,
  figures,
  onClose,
}: {
  row: LeavePolicyBalance;
  figures: Figures;
  onClose: () => void;
}) {
  const { policy, history } = row;
  return (
    <ResponsiveDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={policy.name}
      description={[policy.description, entitlementText(policy)].filter(Boolean).join(" ")}
    >
      <div className="flex min-w-0 flex-col gap-6">
        <CardSection label={`Balance in ${String(figures.year)}`}>
          <Sum figures={figures} />
        </CardSection>
        <CardSection label="History">
          <History rows={history} />
        </CardSection>
      </div>
    </ResponsiveDialog>
  );
}
