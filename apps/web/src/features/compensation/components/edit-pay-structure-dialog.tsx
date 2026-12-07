"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import type { z } from "zod";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { useUpdatePayStructure } from "@/lib/api/generated/compensation/compensation";
import type { PayStructureResponse } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidatePayStructures } from "../hooks/use-invalidate-compensation";
import { paymentMethodOptions } from "../labels";
import { type PayStructureFormValues, payStructureSchema } from "../schemas";

type EditPayStructureDialogProps = {
  structure: PayStructureResponse;
  onClose: () => void;
};

// Edits monthly basic salary and payment method (COMP-10, COMP-13).
export function EditPayStructureDialog({ structure, onClose }: EditPayStructureDialogProps) {
  const invalidate = useInvalidatePayStructures();
  const update = useUpdatePayStructure({ mutation: { onSuccess: invalidate } });
  const form = useForm<PayStructureFormValues, unknown, z.output<typeof payStructureSchema>>({
    resolver: zodResolver(payStructureSchema),
    defaultValues: {
      basicSalary: structure.basicSalary,
      paymentMethod: structure.paymentMethod,
    },
  });

  async function submit(values: z.output<typeof payStructureSchema>) {
    try {
      await update.mutateAsync({ employeeId: structure.employee.id, data: values });
      notify.success("Pay structure updated.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Edit pay structure for ${structure.employee.name}`}
      description="Changes apply from now; no past figures are kept."
      form={form}
      onSubmit={submit}
      submitLabel="Save changes"
    >
      <Field
        variant="number"
        control={form.control}
        name="basicSalary"
        label="Monthly basic salary"
        min={0}
        step={0.01}
        required
      />
      <Field
        variant="select"
        control={form.control}
        name="paymentMethod"
        label="Payment method"
        options={paymentMethodOptions}
        required
      />
    </FormDialog>
  );
}
