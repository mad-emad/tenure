"use client";

import { AltArrowDownIcon } from "@solar-icons/react/linear/alt-arrow-down";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import { HistoryIcon } from "@solar-icons/react/linear/history";
import { SuitcaseIcon } from "@solar-icons/react/linear/suitcase";
import { Tuning2Icon } from "@solar-icons/react/linear/tuning-2";
import Link from "next/link";
import { EmptyState } from "@/components/shared/empty-state";
import { DateText, Duration } from "@/components/shared/format";
import { tagBackgrounds } from "@/components/shared/tag-dot";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { linkClasses } from "@/components/ui/focus";
import type { LeaveHistoryLine, LeavePolicyBalance } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";

type Figures = NonNullable<LeavePolicyBalance["figures"]>;

const historyNames = {
  reset: "Yearly reset",
  grant: "Grant",
  adjustment: "Balance adjustment",
  leaveDay: "Leave taken",
};

// The balance's ledger, closed until asked for: one line per change, the newest balance beside it.
function History({ rows }: { rows: LeaveHistoryLine[] }) {
  return (
    <details className="group/history border-t pt-4">
      <summary
        className={cn(
          "flex cursor-pointer list-none items-center gap-2 text-sm font-medium [&::-webkit-details-marker]:hidden",
          "rounded-sm outline-none focus-visible:ring-2 focus-visible:ring-ring",
        )}
      >
        <HistoryIcon aria-hidden className="size-4 shrink-0 text-muted-foreground" />
        Balance history
        <AltArrowDownIcon
          aria-hidden
          className="ms-auto size-4 shrink-0 text-muted-foreground transition-transform duration-150 ease-out group-open/history:rotate-180"
        />
      </summary>
      {rows.length === 0 ? (
        <EmptyState icon={HistoryIcon} title="No balance activity." />
      ) : (
        <ol className="mt-4 flex max-h-80 flex-col overflow-y-auto">
          {rows.map((row) => (
            <li
              key={`${row.date}-${row.kind}-${row.requestId ?? ""}`}
              className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1 border-t py-2 text-sm first:border-t-0 first:pt-0 last:pb-0"
            >
              <div className="min-w-0 break-words">
                {row.requestId ? (
                  <Link href={routes.leaveRequest(row.requestId)} className={linkClasses}>
                    {historyNames[row.kind]}
                  </Link>
                ) : (
                  <span className="font-medium">{historyNames[row.kind]}</span>
                )}
                <span className="text-muted-foreground">
                  {" "}
                  · <DateText value={row.date} />
                </span>
                {row.note && <p className="text-xs text-muted-foreground">{row.note}</p>}
              </div>
              <span className="text-muted-foreground tabular-nums">
                <span className="font-medium text-foreground">
                  <Duration days={row.amount} />
                </span>{" "}
                · Balance <Duration days={row.balance} />
              </span>
            </li>
          ))}
        </ol>
      )}
    </details>
  );
}

// Where the year's days went, as one bar: taken, booked and waiting eat into what was granted,
// and the rest is what the person may still book. Decorative: every part is written out in the
// figures below it.
function UsageBar({ figures, color }: { figures: Figures; color: string }) {
  const total = Math.max(figures.balance + figures.taken, 0);
  if (total === 0) {
    return null;
  }
  const share = (days: number) => `${String(Math.min(Math.max(days / total, 0), 1) * 100)}%`;
  return (
    <div aria-hidden className="flex h-2 w-full gap-0.5 overflow-hidden rounded-full bg-background">
      <span
        className="rounded-full bg-muted-foreground/60"
        style={{ width: share(figures.taken) }}
      />
      <span
        className="rounded-full bg-muted-foreground/35"
        style={{ width: share(figures.booked) }}
      />
      <span
        className="rounded-full bg-muted-foreground/20"
        style={{ width: share(figures.waiting) }}
      />
      <span
        className={cn("rounded-full", color)}
        style={{ width: share(Math.max(figures.availableNow, 0)) }}
      />
    </div>
  );
}

// Every figure of the balance (LEAVE rules): what may be booked now as the headline, then the
// parts it comes from in one strip on the page's colour, a label over each value (UI-74).
function BalanceFigures({ figures, color }: { figures: Figures; color: string }) {
  const parts = [
    ["Balance", figures.balance],
    ["Taken", figures.taken],
    ["Booked", figures.booked],
    ["Waiting", figures.waiting],
    ["Granted", figures.granted],
    ["Carried forward", figures.carriedForward],
    ["Adjusted", figures.adjusted],
    ...(figures.nextYearBooked || figures.nextYearWaiting
      ? ([
          ["Booked next year", figures.nextYearBooked],
          ["Waiting next year", figures.nextYearWaiting],
        ] as const)
      : []),
  ] as const;
  return (
    <>
      <div className="flex flex-col gap-3">
        <p className="flex flex-wrap items-baseline gap-x-2">
          <span className="text-3xl font-semibold tracking-tight tabular-nums">
            <Duration days={figures.availableNow} />
          </span>
          <span className="text-sm text-muted-foreground">available now</span>
        </p>
        <UsageBar figures={figures} color={color} />
      </div>
      <dl className="grid grid-cols-2 gap-4 rounded-lg bg-background p-4 @md/balance:grid-cols-4">
        {parts.map(([label, value]) => (
          <div className="flex min-w-0 flex-col gap-1" key={label}>
            <dt className="truncate text-xs text-muted-foreground">{label}</dt>
            <dd className="truncate text-base font-semibold tabular-nums">
              <Duration days={value} />
            </dd>
          </div>
        ))}
      </dl>
    </>
  );
}

// How the policy grants and resets, in one quiet sentence.
function Entitlement({ policy }: { policy: LeavePolicyBalance["policy"] }) {
  return (
    <p className="text-sm text-muted-foreground">
      <Duration days={policy.entitlementDays ?? 0} /> per leave year, granted{" "}
      {policy.accrualFrequency}.
      {policy.resetFrequency === "yearly" ? (
        policy.carryForwardDays !== null ? (
          <>
            {" "}
            Resets each January (up to <Duration days={policy.carryForwardDays} /> carry forward).
          </>
        ) : (
          " Resets each January."
        )
      ) : (
        " Balance carries over."
      )}
    </p>
  );
}

function PolicyCard({
  row,
  onAdjust,
}: {
  row: LeavePolicyBalance;
  onAdjust?: (policy: LeavePolicyBalance) => void;
}) {
  const { policy, figures, history } = row;
  const color = tagBackgrounds[policy.color];
  return (
    <Card className="@container/balance">
      <div className="flex items-start justify-between gap-3">
        <div className="flex min-w-0 items-center gap-3">
          {/* The policy's own colour (UI-07) behind its mark; the name is written beside it. */}
          <span
            aria-hidden
            className="relative flex size-10 shrink-0 items-center justify-center overflow-hidden rounded-md bg-background"
          >
            <span className={cn("absolute inset-0 opacity-15", color)} />
            <SuitcaseIcon className="relative size-5" />
          </span>
          <div className="flex min-w-0 flex-col">
            <h3 className="truncate text-base font-semibold">{policy.name}</h3>
            {policy.description && (
              <p className="text-sm text-muted-foreground">{policy.description}</p>
            )}
          </div>
        </div>
        <Badge variant="secondary">{policy.type === "unpaid" ? "Unpaid" : "Paid"}</Badge>
      </div>
      {figures ? (
        <>
          <BalanceFigures figures={figures} color={color} />
          <Entitlement policy={policy} />
          {onAdjust && (
            <Button
              variant="outline"
              className="self-start"
              aria-label={`Adjust balance for ${policy.name}`}
              onClick={() => onAdjust(row)}
            >
              <Tuning2Icon aria-hidden />
              Adjust balance
            </Button>
          )}
          <History rows={history} />
        </>
      ) : (
        <p className="rounded-lg bg-background p-4 text-sm text-muted-foreground">
          This policy has no balance to track.
        </p>
      )}
    </Card>
  );
}

// A person's balances, one card per policy (LEAVE): side by side where the page is wide, each
// card starting at the top so a short one never stretches.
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
    <div
      className={cn("grid grid-cols-1 items-start gap-4", policies.length > 1 && "xl:grid-cols-2")}
    >
      {policies.map((row) => (
        <PolicyCard key={row.policy.id} row={row} onAdjust={onAdjust} />
      ))}
    </div>
  );
}
