"use client";
import { UndoLeftIcon } from "@solar-icons/react/linear/undo-left";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { CloseCircleIcon } from "@solar-icons/react/linear/close-circle";
import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { useRouter } from "next/navigation";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { DateText } from "@/components/shared/format";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { RecordAttachments } from "@/components/shared/record-attachments";
import { StatusBadge } from "@/components/shared/status-badge";
import { routes } from "@/lib/routes";
import {
  useApproveExit,
  useRejectExit,
  useWithdrawExit,
  useAddExitAttachment,
  useDeleteExitAttachment,
} from "@/lib/api/generated/exits/exits";
import type { ExitDetailResponse, ExitOpenItems } from "@/lib/api/generated/model";
import { refreshOnStateChanged, applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateExits } from "../hooks/use-invalidate-exits";
import { decisionSchema } from "../schemas";
import { ExitForm } from "./exit-form";

type Detail = { record: ExitDetailResponse };
function OpenItems({ items }: { items: ExitOpenItems }) {
  const groups = [
    {
      label: "Assets to recover",
      rows: items.heldAssets.map((asset) => asset.tag + " · " + asset.name),
    },
    { label: "Pending leave", rows: items.waitingLeave.map((leave) => leave.policyName) },
    {
      label: "Approved leave after departure",
      rows: items.approvedLeaveAfterLastDay.map((leave) => leave.policyName),
    },
    {
      label: "Attendance corrections",
      rows: items.waitingCorrections.map((request) => request.reason),
    },
    { label: "Expense requests", rows: items.waitingExpenses.map((expense) => expense.title) },
    { label: "Open loans", rows: items.openLoans.map((loan) => loan.loanTypeName) },
    { label: "Direct reports", rows: items.directReports.map((person) => person.name) },
  ];
  return (
    <section className="grid gap-3">
      <h2 className="font-semibold">Open items</h2>
      <p className="text-sm text-muted-foreground">These items do not block approval.</p>
      <dl className="grid gap-3 text-sm sm:grid-cols-2">
        {groups.map((group) => (
          <div key={group.label}>
            <dt className="font-medium">
              {group.label} ({group.rows.length})
            </dt>
            <dd className="wrap-anywhere">{group.rows.join(", ") || "None"}</dd>
          </div>
        ))}
      </dl>
    </section>
  );
}
function Decision({ record, approve, close }: Detail & { approve: boolean; close: () => void }) {
  const accept = useApproveExit(),
    reject = useRejectExit();
  const refresh = useInvalidateExits();
  const form = useForm<{ note: string }>({
    resolver: zodResolver(decisionSchema(approve)),
    defaultValues: { note: "" },
  });
  const reload = () => refresh(record.id, record.employee.id);
  async function submit({ note }: { note: string }) {
    try {
      if (approve) await accept.mutateAsync({ id: record.id, data: { note } });
      else await reject.mutateAsync({ id: record.id, data: { reason: note } });
      await reload();
      close();
    } catch (error) {
      refreshOnStateChanged(error, reload);
      applyProblemDetails(form, error);
    }
  }
  const verb = approve ? "Approve" : "Reject";
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      title={verb + " exit for " + record.employee.name + "?"}
      form={form}
      onSubmit={submit}
      submitLabel={verb + " exit"}
    >
      {approve ? (
        <p>
          Employment ends after <DateText value={record.lastWorkingDate} />.
        </p>
      ) : null}
      {approve && record.openItems ? <OpenItems items={record.openItems} /> : null}
      <Field
        variant="textarea"
        name="note"
        label={approve ? "Note" : "Reason"}
        required={!approve}
        control={form.control}
      />
    </FormDialog>
  );
}
// Runs a change to the request; on 409 `state_changed` (decided or withdrawn meanwhile) it reloads
// the request so its status and actions are current, and rethrows for the dialog (X-43).
function useExitChange(record: ExitDetailResponse) {
  const refresh = useInvalidateExits();
  const reload = () => refresh(record.id, record.employee.id);
  return async (change: () => Promise<unknown>) => {
    try {
      await change();
    } catch (error) {
      refreshOnStateChanged(error, reload);
      throw error;
    }
    await reload();
  };
}
function Files({ record }: Detail) {
  const run = useExitChange(record);
  const add = useAddExitAttachment(),
    remove = useDeleteExitAttachment();
  const { id } = record;
  return (
    <RecordAttachments
      files={record.attachments}
      editable={record.can.manageAttachments}
      limit={5}
      pending={add.isPending}
      samples={[
        { key: "sample/contract.pdf", label: "Contract" },
        { key: "sample/certificate.pdf", label: "Certificate" },
      ]}
      upload={(data) => run(() => add.mutateAsync({ id, data }))}
      detach={(attachmentId) => run(() => remove.mutateAsync({ id, attachmentId }))}
    />
  );
}
function Actions({ record, admin }: Detail & { admin: boolean }) {
  const [action, setAction] = useState<"edit" | "withdraw" | "approve" | "reject" | null>(null);
  const close = () => setAction(null);
  const run = useExitChange(record);
  const router = useRouter();
  const withdraw = useWithdrawExit();
  const { can } = record;
  return (
    <div className="flex flex-wrap gap-2">
      {can.edit ? (
        <Button variant="outline" onClick={() => setAction("edit")}>
          <PenIcon aria-hidden />
          Edit
        </Button>
      ) : null}
      {can.withdraw ? (
        <Button variant="outline" onClick={() => setAction("withdraw")}>
          <UndoLeftIcon aria-hidden />
          Withdraw
        </Button>
      ) : null}
      {can.approve ? (
        <Button onClick={() => setAction("approve")}>
          <CheckCircleIcon aria-hidden />
          Approve
        </Button>
      ) : null}
      {can.reject ? (
        <Button variant="destructive" onClick={() => setAction("reject")}>
          <CloseCircleIcon aria-hidden />
          Reject
        </Button>
      ) : null}
      {action === "edit" ? (
        <ExitForm record={record} termination={record.kind === "termination"} close={close} />
      ) : null}
      {action === "withdraw" ? (
        <ConfirmDialog
          open
          onOpenChange={(open) => {
            if (!open) close();
          }}
          title={`Withdraw the ${record.kind} of ${record.employee.name}?`}
          description="This removes the request and all its attachments."
          confirmLabel="Withdraw request"
          destructive
          onConfirm={() =>
            run(async () => {
              await withdraw.mutateAsync({ id: record.id });
              if (admin) router.replace(routes.admin.exits);
            })
          }
        />
      ) : null}
      {action === "approve" || action === "reject" ? (
        <Decision record={record} approve={action === "approve"} close={close} />
      ) : null}
    </div>
  );
}
export function ExitDetail({ record, admin = false }: Detail & { admin?: boolean }) {
  return (
    <Card>
      <div className="flex flex-wrap items-center gap-3">
        <StatusBadge status={record.status} />
        <span>
          Last working day <DateText value={record.lastWorkingDate} />
        </span>
      </div>
      <p className="text-sm text-muted-foreground">
        Filed by {record.filedBy.name} on <DateText value={record.createdAt} />
      </p>
      <p className="wrap-anywhere whitespace-pre-wrap">{record.reason}</p>
      {record.kind === "termination" ? (
        <p>Discussed with employee · {record.discussedWithEmployee ? "Yes" : "No"}</p>
      ) : null}
      {record.lastDayPassed && record.status === "waiting" ? (
        <p>The proposed last working day has passed. The filer must update it before approval.</p>
      ) : null}
      {record.decidedAt ? (
        <p>
          {record.approvedAutomatically ? "Automatic decision" : record.decidedBy?.name} ·{" "}
          <DateText value={record.decidedAt} /> {record.decisionNote}
        </p>
      ) : null}
      <Files record={record} />
      {record.openItems ? <OpenItems items={record.openItems} /> : null}
      <Actions record={record} admin={admin} />
    </Card>
  );
}
