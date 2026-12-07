"use client";

import { PlusIcon } from "lucide-react";
import Link from "next/link";
import { useState } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { DateText, Money } from "@/components/shared/format";
import { StatusBadge } from "@/components/shared/status-badge";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { useListLoans, useListMyLoans } from "@/lib/api/generated/compensation/compensation";
import type { LoanListItem, PagedResponseOfLoanListItem } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { loanStatuses } from "../labels";
import { LoanFormDialog } from "./loan-form-dialog";

type LoansQuerySlice = {
  data: PagedResponseOfLoanListItem | undefined;
  isPending: boolean;
  isError: boolean;
  error: unknown;
  refetch: () => Promise<unknown>;
};

function LoansTable({ items }: { items: LoanListItem[] }) {
  return (
    <div className="overflow-x-auto rounded-lg border bg-card">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Loan type</TableHead>
            <TableHead>Status</TableHead>
            <TableHead className="text-end">Amount</TableHead>
            <TableHead>Submitted</TableHead>
            <TableHead>Paid out</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {items.map((loan) => (
            <TableRow key={loan.id}>
              <TableCell>
                <Link
                  href={routes.loan(loan.id)}
                  className="font-medium underline-offset-4 hover:underline"
                >
                  {loan.loanTypeName}
                </Link>
              </TableCell>
              <TableCell>
                <StatusBadge status={loanStatuses[loan.status]} />
              </TableCell>
              <TableCell className="text-end">
                <Money amount={loan.amount} />
              </TableCell>
              <TableCell>
                <DateText value={loan.submittedAt} />
              </TableCell>
              <TableCell>
                {loan.paidOutOn === null ? "—" : <DateText value={loan.paidOutOn} />}
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  );
}

function ProfileLoansContent({
  query,
  canRequest,
}: {
  query: LoansQuerySlice;
  canRequest: boolean;
}) {
  const [requesting, setRequesting] = useState(false);

  const requestButton = canRequest ? (
    <Button size="sm" onClick={() => setRequesting(true)}>
      <PlusIcon aria-hidden />
      Request loan
    </Button>
  ) : undefined;

  return (
    <section aria-labelledby="loans-tab-heading" className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 id="loans-tab-heading" className="text-lg font-semibold">
          Loans
        </h2>
        {requestButton}
      </div>
      {query.isPending ? <Skeleton className="h-48 w-full" /> : null}
      {query.isError ? (
        <ErrorState error={query.error} onRetry={() => void query.refetch()} />
      ) : null}
      {query.data !== undefined && query.data.items.length === 0 ? (
        <div className="rounded-lg border bg-card">
          <EmptyState title="No loan requests." action={requestButton} />
        </div>
      ) : null}
      {query.data !== undefined && query.data.items.length > 0 ? (
        <LoansTable items={query.data.items} />
      ) : null}
      {requesting && <LoanFormDialog onClose={() => setRequesting(false)} />}
    </section>
  );
}

function SelfLoansTab() {
  const query = useListMyLoans({ sort: "-submittedAt", pageSize: 50 });
  return <ProfileLoansContent query={query} canRequest />;
}

function PersonLoansTab({ employeeId }: { employeeId: string }) {
  const query = useListLoans({ employeeId, sort: "-submittedAt", pageSize: 50 });
  return <ProfileLoansContent query={query} canRequest={false} />;
}

// The loans tab of a person's private profile (01-product.md M13, D79). Uses the self endpoint on
// one's own profile (LOAN-20) and the Admin list filtered to the person on another profile.
export function LoansProfileTab({ employeeId }: { employeeId: string }) {
  const { user } = useSession();
  return user.employeeId === employeeId ? (
    <SelfLoansTab />
  ) : (
    <PersonLoansTab employeeId={employeeId} />
  );
}
