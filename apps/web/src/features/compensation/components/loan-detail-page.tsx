"use client";

import { UndoLeftIcon } from "@solar-icons/react/linear/undo-left";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { CloseCircleIcon } from "@solar-icons/react/linear/close-circle";
import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import { Banknote2Icon } from "@solar-icons/react/linear/banknote-2";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { DetailList, type DetailRow } from "@/components/shared/detail-list";
import { ErrorState } from "@/components/shared/error-state";
import { DateText, Money } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { StatusBadge } from "@/components/shared/status-badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import {
  useGetLoan,
  useMarkLoanCompleted,
  useMarkLoanPaidOut,
  useWithdrawLoan,
} from "@/lib/api/generated/compensation/compensation";
import type { LoanResponse } from "@/lib/api/generated/model";
import { refreshOnStateChanged } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useInvalidateLoans } from "../hooks/use-invalidate-compensation";
import { loanStatuses } from "../labels";
import { ApproveLoanDialog, RejectLoanDialog } from "./loan-decision-dialogs";
import { LoanFormDialog } from "./loan-form-dialog";

type DialogKind = "edit" | "withdraw" | "approve" | "reject" | "paidOut" | "completed" | null;

function decisionLabel(loan: LoanResponse): string {
  if (loan.status === "rejected") {
    return "Rejected by";
  }
  return loan.approvedAutomatically ? "Approved automatically" : "Approved by";
}

function detailRows(loan: LoanResponse): DetailRow[] {
  const rows: DetailRow[] = [
    { label: "Status", value: <StatusBadge status={loanStatuses[loan.status]} /> },
    {
      label: "Employee",
      value: `${loan.employee.name} (${loan.employee.employeeNumber})`,
    },
    {
      label: "Loan type",
      value: loan.loanType.isActive ? loan.loanType.name : `${loan.loanType.name} (Switched off)`,
    },
    { label: "Amount", value: <Money amount={loan.amount} /> },
    { label: "Submitted", value: <DateText value={loan.submittedAt} show="dateTime" /> },
  ];

  if (loan.employmentEndsOn !== null) {
    rows.push({
      label: "Employment",
      value: (
        <>
          Employment ends on <DateText value={loan.employmentEndsOn} />
        </>
      ),
    });
  }
  if (loan.status === "waiting" && loan.waitingFor.length > 0) {
    rows.push({
      label: "Waiting for",
      value: loan.waitingFor.map((p) => p.name).join(", "),
    });
  }
  rows.push({
    label: "Reason",
    value: <p className="whitespace-pre-line">{loan.reason}</p>,
  });
  if (loan.decidedAt !== null) {
    rows.push({
      label: decisionLabel(loan),
      value: (
        <div>
          {loan.decidedBy === null ? null : `${loan.decidedBy.name}, `}
          <DateText value={loan.decidedAt} show="dateTime" />
          {loan.decisionNote === "" ? null : (
            <p className="mt-1 whitespace-pre-line text-muted-foreground">{loan.decisionNote}</p>
          )}
        </div>
      ),
    });
  }
  if (loan.paidOutOn !== null) {
    rows.push({ label: "Paid out on", value: <DateText value={loan.paidOutOn} /> });
  }
  if (loan.completedOn !== null) {
    rows.push({ label: "Completed on", value: <DateText value={loan.completedOn} /> });
  }
  return rows;
}

function LoanActions({
  loan,
  onSelect,
}: {
  loan: LoanResponse;
  onSelect: (kind: DialogKind) => void;
}) {
  const { can } = loan;
  return (
    <>
      {can.edit ? (
        <Button variant="outline" onClick={() => onSelect("edit")}>
          <PenIcon aria-hidden />
          Edit
        </Button>
      ) : null}
      {can.withdraw ? (
        <Button variant="outline" onClick={() => onSelect("withdraw")}>
          <UndoLeftIcon aria-hidden />
          Withdraw
        </Button>
      ) : null}
      {can.reject ? (
        <Button variant="outline" onClick={() => onSelect("reject")}>
          <CloseCircleIcon aria-hidden />
          Reject
        </Button>
      ) : null}
      {can.approve ? (
        <Button onClick={() => onSelect("approve")}>
          <CheckCircleIcon aria-hidden />
          Approve
        </Button>
      ) : null}
      {can.markPaidOut ? (
        <Button onClick={() => onSelect("paidOut")}>
          <Banknote2Icon aria-hidden />
          Mark paid out
        </Button>
      ) : null}
      {can.markCompleted ? (
        <Button onClick={() => onSelect("completed")}>
          <CheckCircleIcon aria-hidden />
          Mark completed
        </Button>
      ) : null}
    </>
  );
}

function LoanDialogs({
  loan,
  dialog,
  onClose,
}: {
  loan: LoanResponse;
  dialog: DialogKind;
  onClose: () => void;
}) {
  const router = useRouter();
  const invalidate = useInvalidateLoans();
  const onError = (error: unknown) => refreshOnStateChanged(error, invalidate);
  const withdraw = useWithdrawLoan({ mutation: { onError } });
  const markPaidOut = useMarkLoanPaidOut({ mutation: { onSuccess: invalidate, onError } });
  const markCompleted = useMarkLoanCompleted({ mutation: { onSuccess: invalidate, onError } });

  switch (dialog) {
    case "edit":
      return <LoanFormDialog loan={loan} onClose={onClose} />;
    case "approve":
      return <ApproveLoanDialog id={loan.id} employeeName={loan.employee.name} onClose={onClose} />;
    case "reject":
      return <RejectLoanDialog id={loan.id} employeeName={loan.employee.name} onClose={onClose} />;
    case "withdraw":
      return (
        <ConfirmDialog
          open
          onOpenChange={(open) => (open ? undefined : onClose())}
          title="Withdraw this loan request?"
          description="The request is removed. You can submit a new one at any time."
          confirmLabel="Withdraw"
          destructive
          pending={withdraw.isPending}
          onConfirm={async () => {
            await withdraw.mutateAsync({ id: loan.id });
            notify.success("Loan request withdrawn.");
            router.push(routes.loans);
            void invalidate();
          }}
        />
      );
    case "paidOut":
      return (
        <ConfirmDialog
          open
          onOpenChange={(open) => (open ? undefined : onClose())}
          title={`Mark ${loan.employee.name}'s loan as paid out?`}
          description="Today's date is recorded as the paid-out date and the employee is notified."
          confirmLabel="Mark paid out"
          pending={markPaidOut.isPending}
          onConfirm={async () => {
            await markPaidOut.mutateAsync({ id: loan.id });
            notify.success("Loan marked as paid out.");
          }}
        />
      );
    case "completed":
      return (
        <ConfirmDialog
          open
          onOpenChange={(open) => (open ? undefined : onClose())}
          title={`Mark ${loan.employee.name}'s loan as completed?`}
          description="Today's date is recorded as the completion date. This is final."
          confirmLabel="Mark completed"
          pending={markCompleted.isPending}
          onConfirm={async () => {
            await markCompleted.mutateAsync({ id: loan.id });
            notify.success("Loan marked as completed.");
          }}
        />
      );
    case null:
    default:
      return null;
  }
}

// One loan request (LOAN-10 to LOAN-19, LOAN-23), for the requester and Admins. Every action is
// driven by the API's `can` flags (API-25).
export function LoanDetailPage({ id }: { id: string }) {
  const loanQuery = useGetLoan(id);
  const [dialog, setDialog] = useState<DialogKind>(null);

  if (loanQuery.isPending) {
    return <PageSkeleton />;
  }
  if (loanQuery.isError) {
    return (
      <Page>
        <PageHeader title="Loan" />
        <ErrorState
          variant="page"
          error={loanQuery.error}
          onRetry={() => void loanQuery.refetch()}
        />
      </Page>
    );
  }

  const loan = loanQuery.data;
  return (
    <Page>
      <PageHeader
        title={loan.loanType.name}
        description={loan.employee.name}
        actions={<LoanActions loan={loan} onSelect={setDialog} />}
      />
      <Card>
        <DetailList rows={detailRows(loan)} />
      </Card>
      <LoanDialogs loan={loan} dialog={dialog} onClose={() => setDialog(null)} />
    </Page>
  );
}
