"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { DateField } from "@/components/shared/date-fields";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { useAdjustLeaveBalance } from "@/lib/api/generated/leave/leave";
import type { LeavePolicyBalance } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateLeave } from "../hooks/use-invalidate-leave";
import { adjustmentSchema } from "../schemas";

export function AdjustBalanceDialog({
  id,
  row,
  today,
  onClose,
}: {
  id: string;
  row: LeavePolicyBalance;
  today: string;
  onClose: () => void;
}) {
  const adjust = useAdjustLeaveBalance();
  const invalidate = useInvalidateLeave();
  const form = useForm({
    resolver: zodResolver(adjustmentSchema),
    defaultValues: { balanceDays: row.figures?.balance ?? 0, effectiveOn: today, reason: "" },
  });
  return (
    <FormDialog
      open
      title={`Adjust ${row.policy.name}`}
      description="Enter the balance on the effective date and record the reason."
      form={form}
      submitLabel="Save adjustment"
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      onSubmit={async (data) => {
        try {
          await adjust.mutateAsync({ id, leavePolicyId: row.policy.id, data });
          await invalidate();
          notify.success("Leave balance adjusted.");
          onClose();
        } catch (error) {
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field
        variant="number"
        control={form.control}
        name="balanceDays"
        label="Balance in days"
        required
        min={-366}
        max={366}
        step={0.01}
      />
      <DateField
        control={form.control}
        name="effectiveOn"
        label="Effective date"
        max={today}
        required
      />
      <Field variant="textarea" control={form.control} name="reason" label="Reason" required />
    </FormDialog>
  );
}
