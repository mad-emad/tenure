"use client";

import { UndoLeftIcon } from "@solar-icons/react/linear/undo-left";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { CloseCircleIcon } from "@solar-icons/react/linear/close-circle";
import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import { Banknote2Icon } from "@solar-icons/react/linear/banknote-2";
import { useRouter } from "next/navigation";
import { type ReactNode, useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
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
  useGetExpenseRequest,
  useMarkExpenseRequestPaid,
  useWithdrawExpenseRequest,
} from "@/lib/api/generated/expenses/expenses";
import type { ExpenseRequestResponse } from "@/lib/api/generated/model";
import { refreshOnStateChanged } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useInvalidateExpenses } from "../hooks/use-invalidate-expenses";
import { ApproveExpenseDialog, RejectExpenseDialog } from "./expense-decision-dialog";
import { ExpenseFormPage } from "./expense-form-page";
import { ExpenseReceipts } from "./expense-receipts";

function Item({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="min-w-0 break-words">
      <dt className="text-sm text-muted-foreground">{label}</dt>
      <dd>{children}</dd>
    </div>
  );
}

function Details({ request }: { request: ExpenseRequestResponse }) {
  return (
    <>
      <Card>
        <dl className="grid gap-4 sm:grid-cols-2">
          <Item label="Status">
            <StatusBadge status={request.status} />
          </Item>
          <Item label="Total">
            <Money amount={request.total} />
          </Item>
          <Item label="Submitted">
            <DateText value={request.submittedOn} />
          </Item>
          {request.employmentEndsOn && (
            <Item label="Employment">
              Employment ends on <DateText value={request.employmentEndsOn} />
            </Item>
          )}
          {request.waitingFor.length > 0 && (
            <Item label="Waiting for">
              {request.waitingFor.map((person) => person.name).join(", ")}
            </Item>
          )}
          {request.decidedAt && (
            <Item label={request.status === "rejected" ? "Rejected by" : "Approved by"}>
              {request.decidedBy?.name ?? "System (automatic)"} ·{" "}
              <DateText value={request.decidedAt} show="dateTime" />
              {request.decisionNote && (
                <p className="whitespace-pre-wrap text-muted-foreground">{request.decisionNote}</p>
              )}
            </Item>
          )}
          {request.paidOn && (
            <Item label="Paid on">
              <DateText value={request.paidOn} /> · {request.paidBy?.name ?? "System (automatic)"}
            </Item>
          )}
        </dl>
      </Card>
      <section aria-labelledby="expense-items" className="grid gap-3">
        <h2 id="expense-items" className="text-lg font-semibold">
          Items
        </h2>
        {request.items.map((item) => (
          <Card key={item.id}>
            <div className="flex flex-wrap items-start justify-between gap-2">
              <h3 className="min-w-0 font-semibold break-words">{item.title}</h3>
              <Money amount={item.amount} />
            </div>
            <dl className="grid gap-3 sm:grid-cols-2">
              <Item label="Expense date">
                <DateText value={item.spentOn} />
              </Item>
              <Item label="Category">{item.category.name}</Item>
              {item.billNumber && <Item label="Bill number">{item.billNumber}</Item>}
              {item.details && (
                <Item label="Details">
                  <span className="whitespace-pre-wrap">{item.details}</span>
                </Item>
              )}
              {item.values.map((value) => (
                <Item key={value.fieldId} label={value.name}>
                  {value.fieldType === "date" ? <DateText value={value.value} /> : value.value}
                </Item>
              ))}
            </dl>
            <ExpenseReceipts id={request.id} item={item} editable={request.can.edit} />
          </Card>
        ))}
      </section>
    </>
  );
}

type Action = "edit" | "withdraw" | "approve" | "reject" | "pay";

function RequestActions({
  request,
  onAction,
}: {
  request: ExpenseRequestResponse;
  onAction: (action: Action) => void;
}) {
  return (
    <>
      {request.can.edit && (
        <Button variant="outline" onClick={() => onAction("edit")}>
          <PenIcon aria-hidden />
          Edit
        </Button>
      )}
      {request.can.withdraw && (
        <Button variant="outline" onClick={() => onAction("withdraw")}>
          <UndoLeftIcon aria-hidden />
          Withdraw
        </Button>
      )}
      {request.can.reject && (
        <Button variant="outline" onClick={() => onAction("reject")}>
          <CloseCircleIcon aria-hidden />
          Reject
        </Button>
      )}
      {request.can.approve && (
        <Button onClick={() => onAction("approve")}>
          <CheckCircleIcon aria-hidden />
          Approve
        </Button>
      )}
      {request.can.markPaid && (
        <Button onClick={() => onAction("pay")}>
          <Banknote2Icon aria-hidden />
          Mark paid
        </Button>
      )}
    </>
  );
}

export function ExpenseDetailPage({ id }: { id: string }) {
  const router = useRouter();
  const expense = useGetExpenseRequest(id);
  const invalidate = useInvalidateExpenses();
  const onError = (error: unknown) => refreshOnStateChanged(error, () => invalidate(id));
  const withdraw = useWithdrawExpenseRequest({ mutation: { onError } });
  const pay = useMarkExpenseRequestPaid({ mutation: { onError } });
  const [action, setAction] = useState<Action | null>(null);
  const close = () => setAction(null);
  if (expense.isPending) return <PageSkeleton />;
  if (expense.isError)
    return (
      <Page>
        <PageHeader title="Expense request" />
        <ErrorState variant="page" error={expense.error} onRetry={() => void expense.refetch()} />
      </Page>
    );
  const request = expense.data;
  if (action === "edit" && request.can.edit)
    return <ExpenseFormPage request={request} onCancel={close} />;
  return (
    <Page>
      <PageHeader
        title={request.title}
        description={request.employee.name}
        actions={<RequestActions request={request} onAction={setAction} />}
      />
      <Details request={request} />
      {action === "approve" && <ApproveExpenseDialog id={id} onClose={close} />}
      {action === "reject" && <RejectExpenseDialog id={id} onClose={close} />}
      <ConfirmDialog
        open={action === "pay"}
        onOpenChange={(open) => {
          if (!open) close();
        }}
        title="Mark this expense request paid?"
        description="Confirm that the requester has been reimbursed."
        confirmLabel="Mark paid"
        pending={pay.isPending}
        onConfirm={async () => {
          await pay.mutateAsync({ id });
          await invalidate(id);
          notify.success("Expense request marked paid.");
        }}
      />
      <ConfirmDialog
        open={action === "withdraw"}
        onOpenChange={(open) => {
          if (!open) close();
        }}
        title="Withdraw this expense request?"
        description="The request and its receipts will be removed."
        confirmLabel="Withdraw"
        destructive
        pending={withdraw.isPending}
        onConfirm={async () => {
          await withdraw.mutateAsync({ id });
          notify.success("Expense request withdrawn.");
          router.push(routes.expenses);
          void invalidate();
        }}
      />
    </Page>
  );
}
