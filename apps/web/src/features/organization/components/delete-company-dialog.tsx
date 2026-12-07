"use client";

import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { notify } from "@/components/shared/notify";
import { useDeleteCompany } from "@/lib/api/generated/organization/organization";
import { problemMessage } from "@/lib/api/problem";
import { useInvalidateCompanies } from "../hooks/use-invalidate-companies";

type DeleteCompanyDialogProps = {
  company: { id: string; name: string };
  onClose: () => void;
  /** After the delete, for example to leave the deleted company's page. */
  onDeleted: () => void;
};

// Deleting is permanent, so the person types the company's name (X-33, UI-29). A refusal because
// the company is in use (ORG-12) or is the last one (ORG-13) stays in the dialog.
export function DeleteCompanyDialog({ company, onClose, onDeleted }: DeleteCompanyDialogProps) {
  const invalidate = useInvalidateCompanies();
  const remove = useDeleteCompany({ mutation: { onSuccess: invalidate } });

  return (
    <ConfirmDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Delete company ${company.name}?`}
      description="Its logo and comments are deleted with it. This cannot be undone."
      confirmLabel="Delete company"
      variant="typed"
      recordName={company.name}
      pending={remove.isPending}
      error={remove.error === null ? undefined : problemMessage(remove.error, "company")}
      onConfirm={async () => {
        await remove.mutateAsync({ id: company.id });
        notify.success("Company deleted.");
        onDeleted();
      }}
    />
  );
}
