"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import type { z } from "zod";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import {
  useListLoanTypeOptions,
  useRequestLoan,
  useUpdateLoan,
} from "@/lib/api/generated/compensation/compensation";
import type { LoanResponse } from "@/lib/api/generated/model";
import { applyProblemDetails, refreshOnStateChanged } from "@/lib/api/problem";
import { useInvalidateLoans } from "../hooks/use-invalidate-compensation";
import { type LoanFormValues, loanSchema } from "../schemas";

type LoanFormDialogProps = {
  /** Present when editing a Waiting loan; omitted when requesting a new one. */
  loan?: LoanResponse;
  onClose: () => void;
};

function defaultValuesFor(loan: LoanResponse | undefined): LoanFormValues {
  if (loan === undefined) {
    return { loanTypeId: "", amount: null, reason: "" };
  }
  return {
    loanTypeId: loan.loanType.isActive ? loan.loanType.id : "",
    amount: loan.amount,
    reason: loan.reason,
  };
}

function loanTypePlaceholder(isPending: boolean, optionCount: number): string {
  if (isPending) {
    return "Loading loan types...";
  }
  return optionCount === 0 ? "No active loan types available" : "Choose a loan type";
}

function inactiveTypeHint(loan: LoanResponse | undefined): string | undefined {
  if (loan === undefined || loan.loanType.isActive) {
    return undefined;
  }
  return `${loan.loanType.name} is switched off. Choose an active loan type.`;
}

/** Requests a new loan (LOAN-10) or edits an existing Waiting loan (LOAN-11). */
export function LoanFormDialog({ loan, onClose }: LoanFormDialogProps) {
  const invalidate = useInvalidateLoans();
  const request = useRequestLoan({ mutation: { onSuccess: invalidate } });
  const update = useUpdateLoan({
    mutation: {
      onSuccess: invalidate,
      onError: (error) => refreshOnStateChanged(error, invalidate),
    },
  });
  const typesQuery = useListLoanTypeOptions();
  const typeOptions = (typesQuery.data ?? []).map((t) => ({ value: t.id, label: t.name }));

  const form = useForm<LoanFormValues, unknown, z.output<typeof loanSchema>>({
    resolver: zodResolver(loanSchema),
    defaultValues: defaultValuesFor(loan),
  });

  async function submit(values: z.output<typeof loanSchema>) {
    try {
      if (loan === undefined) {
        await request.mutateAsync({ data: values });
        notify.success("Loan request submitted.");
      } else {
        await update.mutateAsync({ id: loan.id, data: values });
        notify.success("Loan request updated.");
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
      title={loan === undefined ? "Request a loan" : "Edit loan request"}
      description={
        loan === undefined
          ? "An Admin will review your request."
          : "Changes can be made only while the loan is waiting for a decision."
      }
      form={form}
      onSubmit={submit}
      submitLabel={loan === undefined ? "Submit request" : "Save changes"}
    >
      <Field
        variant="select"
        control={form.control}
        name="loanTypeId"
        label="Loan type"
        placeholder={loanTypePlaceholder(typesQuery.isPending, typeOptions.length)}
        hint={inactiveTypeHint(loan)}
        options={typeOptions}
        disabled={typesQuery.isPending || typeOptions.length === 0}
        required
      />
      <Field
        variant="number"
        control={form.control}
        name="amount"
        label="Amount"
        min={0.01}
        step={0.01}
        required
      />
      <Field
        variant="textarea"
        control={form.control}
        name="reason"
        label="Reason"
        placeholder="Explain why you need this loan"
        required
      />
    </FormDialog>
  );
}
