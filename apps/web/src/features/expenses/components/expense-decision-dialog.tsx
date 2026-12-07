"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import {
  useApproveExpenseRequest,
  useRejectExpenseRequest,
} from "@/lib/api/generated/expenses/expenses";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateExpenses } from "../hooks/use-invalidate-expenses";

const approvalSchema = z.object({ note: z.string().trim().max(500) });
const rejectionSchema = z.object({ reason: z.string().trim().min(1, "Enter a reason.").max(500) });

export function ApproveExpenseDialog({ id, onClose }: { id: string; onClose: () => void }) {
  const approve = useApproveExpenseRequest();
  const invalidate = useInvalidateExpenses();
  const form = useForm({ resolver: zodResolver(approvalSchema), defaultValues: { note: "" } });
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title="Approve expense request?"
      form={form}
      submitLabel="Approve"
      onSubmit={async (data) => {
        try {
          await approve.mutateAsync({ id, data });
          await invalidate(id);
          notify.success("Expense request approved.");
          onClose();
        } catch (error) {
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field control={form.control} name="note" label="Note" variant="textarea" />
    </FormDialog>
  );
}

export function RejectExpenseDialog({ id, onClose }: { id: string; onClose: () => void }) {
  const reject = useRejectExpenseRequest();
  const invalidate = useInvalidateExpenses();
  const form = useForm({ resolver: zodResolver(rejectionSchema), defaultValues: { reason: "" } });
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title="Reject expense request?"
      description="The requester will see the reason. This decision is final."
      form={form}
      submitLabel="Reject"
      onSubmit={async (data) => {
        try {
          await reject.mutateAsync({ id, data });
          await invalidate(id);
          notify.success("Expense request rejected.");
          onClose();
        } catch (error) {
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field control={form.control} name="reason" label="Reason" variant="textarea" required />
    </FormDialog>
  );
}
