"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import type { z } from "zod";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import {
  useCreateSalaryComponent,
  useUpdateSalaryComponent,
} from "@/lib/api/generated/compensation/compensation";
import type { SalaryComponentResponse } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateSalaryComponents } from "../hooks/use-invalidate-compensation";
import { componentKindOptions } from "../labels";
import { type SalaryComponentFormValues, salaryComponentSchema } from "../schemas";

type SalaryComponentFormDialogProps = {
  /** Present when editing an existing salary component; omitted when creating a new one. */
  component?: SalaryComponentResponse;
  onClose: () => void;
};

function defaultValuesFor(
  component: SalaryComponentResponse | undefined,
): SalaryComponentFormValues {
  if (component === undefined) {
    return { name: "", description: "", kind: "earning", isActive: true };
  }
  return {
    name: component.name,
    description: component.description,
    kind: component.kind,
    isActive: component.isActive,
  };
}

/** Creates or edits a salary component in the catalogue (COMP-01, COMP-04, COMP-05). */
export function SalaryComponentFormDialog({ component, onClose }: SalaryComponentFormDialogProps) {
  const invalidate = useInvalidateSalaryComponents();
  const create = useCreateSalaryComponent({ mutation: { onSuccess: invalidate } });
  const update = useUpdateSalaryComponent({ mutation: { onSuccess: invalidate } });
  const kindLocked = component !== undefined && component.peopleCount > 0;

  const form = useForm<SalaryComponentFormValues, unknown, z.output<typeof salaryComponentSchema>>({
    resolver: zodResolver(salaryComponentSchema),
    defaultValues: defaultValuesFor(component),
  });

  async function submit(values: z.output<typeof salaryComponentSchema>) {
    try {
      if (component === undefined) {
        await create.mutateAsync({ data: values });
        notify.success("Salary component added.");
      } else {
        await update.mutateAsync({ id: component.id, data: values });
        notify.success("Salary component updated.");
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
      title={component === undefined ? "Add salary component" : `Edit ${component.name}`}
      form={form}
      onSubmit={submit}
      submitLabel={component === undefined ? "Add component" : "Save changes"}
    >
      <Field variant="text" control={form.control} name="name" label="Name" required />
      <Field
        variant="select"
        control={form.control}
        name="kind"
        label="Kind"
        options={componentKindOptions}
        disabled={kindLocked}
        hint={
          kindLocked
            ? "Kind cannot be changed while this component is assigned to people."
            : undefined
        }
        required
      />
      <Field
        variant="textarea"
        control={form.control}
        name="description"
        label="Description"
        placeholder="Optional notes on how this component is used"
      />
      <Field
        variant="switch"
        control={form.control}
        name="isActive"
        label="Available for new pay structures"
        hint="Switching off hides it from new assignments without changing existing pay structures."
      />
    </FormDialog>
  );
}
