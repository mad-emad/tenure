"use client";

import { HistoryIcon } from "@solar-icons/react/linear/history";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import Link from "next/link";
import { EmptyState } from "@/components/shared/empty-state";
import { DateText, Duration } from "@/components/shared/format";
import { TagDot } from "@/components/shared/tag-dot";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import type { LeaveHistoryLine, LeavePolicyBalance } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";

const historyNames = {
  reset: "Yearly reset",
  grant: "Grant",
  adjustment: "Balance adjustment",
  leaveDay: "Leave taken",
};

function History({ rows }: { rows: LeaveHistoryLine[] }) {
  return (
    <details className="grid gap-3">
      <summary className="cursor-pointer font-medium">Balance history</summary>
      {rows.length === 0 ? (
        <EmptyState icon={HistoryIcon} title="No balance activity." />
      ) : (
        <ol className="mt-3 grid max-h-80 gap-2 overflow-y-auto">
          {rows.map((row) => (
            <li
              key={`${row.date}-${row.kind}-${row.requestId ?? ""}`}
              className="flex flex-wrap justify-between gap-x-4 gap-y-1 border-b pb-2"
            >
              <div className="min-w-0 break-words">
                <DateText value={row.date} /> ·{" "}
                {row.requestId ? (
                  <Link href={routes.leaveRequest(row.requestId)} className="underline">
                    {historyNames[row.kind]}
                  </Link>
                ) : (
                  historyNames[row.kind]
                )}
                {row.note && <p className="text-sm text-muted-foreground">{row.note}</p>}
              </div>
              <span className="text-sm">
                <Duration days={row.amount} /> · Balance <Duration days={row.balance} />
              </span>
            </li>
          ))}
        </ol>
      )}
    </details>
  );
}

function BalanceFigures({ figures }: { figures: NonNullable<LeavePolicyBalance["figures"]> }) {
  const parts = [
    ["Balance", figures.balance],
    ["Carried forward", figures.carriedForward],
    ["Granted", figures.granted],
    ["Adjusted", figures.adjusted],
    ["Taken", figures.taken],
    ["Booked", figures.booked],
    ["Waiting", figures.waiting],
    ...(figures.nextYearBooked || figures.nextYearWaiting
      ? ([
          ["Booked next year", figures.nextYearBooked],
          ["Waiting next year", figures.nextYearWaiting],
        ] as const)
      : []),
  ] as const;
  return (
    <>
      <p className="text-lg font-semibold">
        <Duration days={figures.availableNow} /> available now
      </p>
      <dl className="grid gap-x-8 gap-y-2 sm:grid-cols-2">
        {parts.map(([label, value]) => (
          <div className="flex justify-between gap-3" key={label}>
            <dt className="text-muted-foreground">{label}</dt>
            <dd>
              <Duration days={value} />
            </dd>
          </div>
        ))}
      </dl>
    </>
  );
}

export function LeaveBalances({
  policies,
  onAdjust,
}: {
  policies: LeavePolicyBalance[];
  onAdjust?: (policy: LeavePolicyBalance) => void;
}) {
  if (policies.length === 0)
    return <EmptyState icon={DocumentTextIcon} title="No leave policies apply to this person." />;
  return (
    <div className="grid gap-3">
      {policies.map((row) => {
        const { policy, figures, history } = row;
        return (
          <Card key={policy.id}>
            <div className="flex flex-wrap items-center justify-between gap-2">
              <h3 className="flex items-center gap-2 font-semibold">
                <TagDot color={policy.color} /> {policy.name}
              </h3>
              <span className="text-sm text-muted-foreground">
                {policy.type === "unpaid" ? "Unpaid" : "Paid"}
              </span>
            </div>
            {policy.description && (
              <p className="text-sm text-muted-foreground">{policy.description}</p>
            )}
            {figures ? (
              <>
                <p className="text-sm text-muted-foreground">
                  <Duration days={policy.entitlementDays ?? 0} /> per leave year, granted{" "}
                  {policy.accrualFrequency}.
                  {policy.resetFrequency === "yearly" ? (
                    policy.carryForwardDays !== null ? (
                      <>
                        {" "}
                        Resets each January (up to <Duration days={policy.carryForwardDays} /> carry
                        forward).
                      </>
                    ) : (
                      " Resets each January."
                    )
                  ) : (
                    " Balance carries over."
                  )}
                </p>
                <BalanceFigures figures={figures} />
                {onAdjust && (
                  <Button
                    variant="outline"
                    className="justify-self-start"
                    aria-label={`Adjust balance for ${policy.name}`}
                    onClick={() => onAdjust(row)}
                  >
                    Adjust balance
                  </Button>
                )}
                <History rows={history} />
              </>
            ) : (
              <p className="text-sm text-muted-foreground">This policy has no balance to track.</p>
            )}
          </Card>
        );
      })}
    </div>
  );
}
