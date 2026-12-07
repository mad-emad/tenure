"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import type { ListDepartmentsItem } from "@/lib/api/generated/model";
import {
  useCreateDepartment,
  useUpdateDepartment,
} from "@/lib/api/generated/organization/organization";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateDepartments } from "../hooks/use-invalidate-departments";
import { type DepartmentFormValues, departmentSchema } from "../schemas";

type DepartmentFormDialogProps = {
  department: ListDepartmentsItem | null;
  onClose: () => void;
};

// Adds a department, or edits one when `department` is given (UI-45: a short form in a dialog).
export function DepartmentFormDialog({ department, onClose }: DepartmentFormDialogProps) {
  const invalidate = useInvalidateDepartments(department?.id);
  const create = useCreateDepartment({ mutation: { onSuccess: invalidate } });
  const update = useUpdateDepartment({ mutation: { onSuccess: invalidate } });
  const form = useForm<DepartmentFormValues>({
    resolver: zodResolver(departmentSchema),
    defaultValues: { name: department?.name ?? "", description: department?.description ?? "" },
  });

  async function submit(values: DepartmentFormValues) {
    try {
      if (department) {
        await update.mutateAsync({ id: department.id, data: values });
      } else {
        await create.mutateAsync({ data: values });
      }
      notify.success(department ? "Department saved." : "Department added.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error); // common.conflict lands on the "name" field
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={department ? "Edit department" : "Add department"}
      form={form}
      onSubmit={submit}
      submitLabel={department ? "Save" : "Add department"}
    >
      <Field variant="text" control={form.control} name="name" label="Name" required />
      <Field variant="textarea" control={form.control} name="description" label="Description" />
    </FormDialog>
  );
}
