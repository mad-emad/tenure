"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import type { z } from "zod";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import {
  useCreateLoanType,
  useUpdateLoanType,
} from "@/lib/api/generated/compensation/compensation";
import type { LoanTypeResponse } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateLoanTypes } from "../hooks/use-invalidate-compensation";
import { type LoanTypeFormValues, loanTypeSchema } from "../schemas";

type LoanTypeFormDialogProps = {
  /** Present when editing an existing loan type; omitted when creating a new one. */
  loanType?: LoanTypeResponse;
  onClose: () => void;
};

/** Creates or edits a loan type (LOAN-01, LOAN-02). */
export function LoanTypeFormDialog({ loanType, onClose }: LoanTypeFormDialogProps) {
  const invalidate = useInvalidateLoanTypes();
  const create = useCreateLoanType({ mutation: { onSuccess: invalidate } });
  const update = useUpdateLoanType({ mutation: { onSuccess: invalidate } });
  const editing = loanType !== undefined;

  const form = useForm<LoanTypeFormValues, unknown, z.output<typeof loanTypeSchema>>({
    resolver: zodResolver(loanTypeSchema),
    defaultValues: {
      name: loanType?.name ?? "",
      description: loanType?.description ?? "",
      isActive: loanType?.isActive ?? true,
    },
  });

  async function submit(values: z.output<typeof loanTypeSchema>) {
    try {
      if (editing) {
        await update.mutateAsync({ id: loanType.id, data: values });
        notify.success("Loan type updated.");
      } else {
        await create.mutateAsync({ data: values });
        notify.success("Loan type added.");
      }
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={editing ? `Edit ${loanType.name}` : "Add loan type"}
      form={form}
      onSubmit={submit}
      submitLabel={editing ? "Save changes" : "Add loan type"}
    >
      <Field variant="text" control={form.control} name="name" label="Name" required />
      <Field
        variant="textarea"
        control={form.control}
        name="description"
        label="Description"
        placeholder="Optional guidance for employees requesting this loan type"
      />
      <Field
        variant="switch"
        control={form.control}
        name="isActive"
        label="Available for new loan requests"
        hint="Switching off keeps it from new requests without affecting existing loans."
      />
    </FormDialog>
  );
}
