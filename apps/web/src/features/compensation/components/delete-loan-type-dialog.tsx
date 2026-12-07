"use client";

import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { notify } from "@/components/shared/notify";
import { useDeleteLoanType } from "@/lib/api/generated/compensation/compensation";
import { problemMessage } from "@/lib/api/problem";
import { useInvalidateLoanTypes } from "../hooks/use-invalidate-compensation";

type DeleteLoanTypeDialogProps = {
  loanType: { id: string; name: string };
  onClose: () => void;
};

/** Permanent delete with typed name confirmation (LOAN-03, X-32, UI-29). */
export function DeleteLoanTypeDialog({ loanType, onClose }: DeleteLoanTypeDialogProps) {
  const invalidate = useInvalidateLoanTypes();
  const remove = useDeleteLoanType({ mutation: { onSuccess: invalidate } });

  return (
    <ConfirmDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Delete loan type ${loanType.name}?`}
      description="This permanently removes the loan type. Loan types referenced by any loan cannot be deleted."
      confirmLabel="Delete loan type"
      variant="typed"
      recordName={loanType.name}
      pending={remove.isPending}
      error={remove.error === null ? undefined : problemMessage(remove.error, "loan type")}
      onConfirm={async () => {
        await remove.mutateAsync({ id: loanType.id });
        notify.success("Loan type deleted.");
      }}
    />
  );
}
