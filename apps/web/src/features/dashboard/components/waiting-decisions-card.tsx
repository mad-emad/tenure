import { HourglassIcon } from "@solar-icons/react/linear/hourglass";
import { ArrowRightIcon } from "@solar-icons/react/linear/arrow-right";
import type { Route } from "next";
import Link from "next/link";
import type { GetDashboardWaitingDecisions } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { RowList, SectionCard } from "@/components/shared/section-card";
import { linkClasses } from "@/components/ui/focus";
import { cn } from "@/lib/utils";

type Row = { key: keyof GetDashboardWaitingDecisions; label: string; href: Route };

// Each count opens the matching filtered list (DASH-11).
const rows: Row[] = [
  { key: "leaveRequests", label: "Leave requests", href: `${routes.admin.leave}?status=waiting` },
  {
    key: "attendanceCorrections",
    label: "Attendance corrections",
    href: `${routes.admin.attendanceCorrections}?status=waiting`,
  },
  {
    key: "expenseRequests",
    label: "Expense requests",
    href: `${routes.admin.expenses}?status=waiting`,
  },
  {
    key: "expensesToPay",
    label: "Expenses to pay",
    href: `${routes.admin.expenses}?status=approved`,
  },
  { key: "loans", label: "Loans", href: `${routes.admin.loans}?status=waiting` },
  { key: "documents", label: "Documents", href: `${routes.admin.documents}?tab=waiting` },
  { key: "exits", label: "Exits", href: `${routes.admin.exits}?tab=waiting` },
];

// Waiting decisions (DASH-11): organization-wide counts, each a link to its list.
export function WaitingDecisionsCard({ waiting }: { waiting: GetDashboardWaitingDecisions }) {
  const total = rows.reduce((sum, row) => sum + waiting[row.key], 0);
  return (
    <SectionCard
      title="Waiting decisions"
      icon={HourglassIcon}
      action={<span className="text-sm text-muted-foreground tabular-nums">{total} in all</span>}
    >
      <RowList>
        {rows.map((row) => (
          <li key={row.key}>
            <Link
              href={row.href}
              className={cn(linkClasses, "flex items-center justify-between gap-4 py-2")}
            >
              <span className="min-w-0 truncate">{row.label}</span>
              <span className="flex items-center gap-1 font-medium tabular-nums">
                {waiting[row.key]}
                <ArrowRightIcon
                  aria-hidden
                  className="size-4 text-muted-foreground rtl:rotate-180"
                />
              </span>
            </Link>
          </li>
        ))}
      </RowList>
    </SectionCard>
  );
}
