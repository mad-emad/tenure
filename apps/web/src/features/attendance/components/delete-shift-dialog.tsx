"use client";

import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { notify } from "@/components/shared/notify";
import { useDeleteShift } from "@/lib/api/generated/attendance/attendance";
import type { ListShiftsItem } from "@/lib/api/generated/model";
import { problemMessage } from "@/lib/api/problem";
import { useInvalidateShifts } from "../hooks/use-invalidate-shifts";

// A shift anyone has ever worked cannot be deleted (SHF-05); the refusal names what uses it and
// stays in the dialog.
export function DeleteShiftDialog({
  shift,
  onClose,
}: {
  shift: ListShiftsItem;
  onClose: () => void;
}) {
  const invalidate = useInvalidateShifts();
  const remove = useDeleteShift({ mutation: { onSuccess: invalidate } });
  return (
    <ConfirmDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Delete shift ${shift.name}?`}
      description="This cannot be undone."
      confirmLabel="Delete shift"
      variant="typed"
      recordName={shift.name}
      pending={remove.isPending}
      error={remove.error === null ? undefined : problemMessage(remove.error, "shift")}
      onConfirm={async () => {
        await remove.mutateAsync({ id: shift.id });
        notify.success("Shift deleted.");
      }}
    />
  );
}
