"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import type { z } from "zod";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { useApproveLoan, useRejectLoan } from "@/lib/api/generated/compensation/compensation";
import { applyProblemDetails, refreshOnStateChanged } from "@/lib/api/problem";
import { useInvalidateLoans } from "../hooks/use-invalidate-compensation";
import {
  type ApproveLoanFormValues,
  approveLoanSchema,
  type RejectLoanFormValues,
  rejectLoanSchema,
} from "../schemas";

/** Approves a Waiting loan with an optional note (LOAN-15). */
export function ApproveLoanDialog({
  id,
  employeeName,
  onClose,
}: {
  id: string;
  employeeName: string;
  onClose: () => void;
}) {
  const invalidate = useInvalidateLoans();
  const approve = useApproveLoan({
    mutation: {
      onSuccess: invalidate,
      onError: (error) => refreshOnStateChanged(error, invalidate),
    },
  });
  const form = useForm<ApproveLoanFormValues, unknown, z.output<typeof approveLoanSchema>>({
    resolver: zodResolver(approveLoanSchema),
    defaultValues: { note: "" },
  });

  async function submit(values: z.output<typeof approveLoanSchema>) {
    try {
      await approve.mutateAsync({ id, data: { note: values.note === "" ? null : values.note } });
      notify.success("Loan approved.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Approve loan for ${employeeName}?`}
      description="The requester is notified. You can mark it paid out once funds are disbursed."
      form={form}
      onSubmit={submit}
      submitLabel="Approve loan"
    >
      <Field
        variant="textarea"
        control={form.control}
        name="note"
        label="Note"
        placeholder="Optional note for the requester"
      />
    </FormDialog>
  );
}

/** Rejects a Waiting loan with a required reason (LOAN-16). */
export function RejectLoanDialog({
  id,
  employeeName,
  onClose,
}: {
  id: string;
  employeeName: string;
  onClose: () => void;
}) {
  const invalidate = useInvalidateLoans();
  const reject = useRejectLoan({
    mutation: {
      onSuccess: invalidate,
      onError: (error) => refreshOnStateChanged(error, invalidate),
    },
  });
  const form = useForm<RejectLoanFormValues, unknown, z.output<typeof rejectLoanSchema>>({
    resolver: zodResolver(rejectLoanSchema),
    defaultValues: { reason: "" },
  });

  async function submit(values: z.output<typeof rejectLoanSchema>) {
    try {
      await reject.mutateAsync({ id, data: values });
      notify.success("Loan rejected.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Reject loan for ${employeeName}?`}
      description="This decision is final and the reason is shared with the requester."
      form={form}
      onSubmit={submit}
      submitLabel="Reject loan"
    >
      <Field variant="textarea" control={form.control} name="reason" label="Why" required />
    </FormDialog>
  );
}
