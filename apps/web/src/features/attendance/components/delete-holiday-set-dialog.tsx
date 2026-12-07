"use client";

import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { notify } from "@/components/shared/notify";
import { useDeleteHolidaySet } from "@/lib/api/generated/attendance/attendance";
import type { ListHolidaySetsItem } from "@/lib/api/generated/model";
import { problemMessage } from "@/lib/api/problem";
import { useInvalidateShifts } from "../hooks/use-invalidate-shifts";

// A set linked to a shift cannot be deleted (SHF-34): the refusal names the shifts and stays here.
export function DeleteHolidaySetDialog({
  set,
  onClose,
}: {
  set: ListHolidaySetsItem;
  onClose: () => void;
}) {
  const invalidate = useInvalidateShifts();
  const remove = useDeleteHolidaySet({ mutation: { onSuccess: invalidate } });
  return (
    <ConfirmDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Delete holiday set ${set.name}?`}
      description="Its holidays are deleted with it. This cannot be undone."
      confirmLabel="Delete holiday set"
      variant="typed"
      recordName={set.name}
      pending={remove.isPending}
      error={remove.error === null ? undefined : problemMessage(remove.error, "holiday set")}
      onConfirm={async () => {
        await remove.mutateAsync({ id: set.id });
        notify.success("Holiday set deleted.");
      }}
    />
  );
}
