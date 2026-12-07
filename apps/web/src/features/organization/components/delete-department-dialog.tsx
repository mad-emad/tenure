"use client";

import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { notify } from "@/components/shared/notify";
import type { ListDepartmentsItem } from "@/lib/api/generated/model";
import { useDeleteDepartment } from "@/lib/api/generated/organization/organization";
import { problemMessage } from "@/lib/api/problem";
import { useInvalidateDepartments } from "../hooks/use-invalidate-departments";

type DeleteDepartmentDialogProps = { department: ListDepartmentsItem; onClose: () => void };

// Deleting is permanent, so the person types the department's name (X-33, UI-29). A refusal
// because the department is in use stays in the dialog as the sentence of X-32.
export function DeleteDepartmentDialog({ department, onClose }: DeleteDepartmentDialogProps) {
  const invalidate = useInvalidateDepartments();
  // `unknown` until error responses carry ProblemDetails in the contract (WP-04 report, request 1).
  const remove = useDeleteDepartment<unknown>({ mutation: { onSuccess: invalidate } });

  return (
    <ConfirmDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Delete department ${department.name}?`}
      description="This cannot be undone."
      confirmLabel="Delete department"
      variant="typed"
      recordName={department.name}
      pending={remove.isPending}
      error={remove.error === null ? undefined : problemMessage(remove.error, "department")}
      onConfirm={async () => {
        await remove.mutateAsync({ id: department.id });
        notify.success("Department deleted.");
        onClose();
      }}
    />
  );
}
