"use client";

import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { notify } from "@/components/shared/notify";
import { useDeleteSalaryComponent } from "@/lib/api/generated/compensation/compensation";
import { problemMessage } from "@/lib/api/problem";
import { useInvalidateSalaryComponents } from "../hooks/use-invalidate-compensation";

type DeleteSalaryComponentDialogProps = {
  component: { id: string; name: string };
  onClose: () => void;
};

/** Permanent delete with typed name confirmation (COMP-05, X-32, UI-29). */
export function DeleteSalaryComponentDialog({
  component,
  onClose,
}: DeleteSalaryComponentDialogProps) {
  const invalidate = useInvalidateSalaryComponents();
  const remove = useDeleteSalaryComponent({ mutation: { onSuccess: invalidate } });

  return (
    <ConfirmDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Delete salary component ${component.name}?`}
      description="This permanently removes the component from the catalogue. Components assigned to anyone cannot be deleted."
      confirmLabel="Delete component"
      variant="typed"
      recordName={component.name}
      pending={remove.isPending}
      error={remove.error === null ? undefined : problemMessage(remove.error, "salary component")}
      onConfirm={async () => {
        await remove.mutateAsync({ id: component.id });
        notify.success("Salary component deleted.");
      }}
    />
  );
}
