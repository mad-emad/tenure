"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import type { MilestoneResponse } from "@/lib/api/generated/model";
import {
  useCreateMilestone,
  useUpdateMilestone,
} from "@/lib/api/generated/organization/organization";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateAbout } from "../hooks/use-invalidate-about";
import { type MilestoneFormValues, type MilestoneValues, milestoneSchema } from "../schemas";

type MilestoneFormDialogProps = {
  milestone: MilestoneResponse | null;
  currentYear: number;
  onClose: () => void;
};

// Adds a milestone, or edits one when `milestone` is given (ORG-42). Its image is changed on the
// page, beside the milestone.
export function MilestoneFormDialog({ milestone, currentYear, onClose }: MilestoneFormDialogProps) {
  const invalidate = useInvalidateAbout();
  const create = useCreateMilestone({ mutation: { onSuccess: invalidate } });
  const update = useUpdateMilestone({ mutation: { onSuccess: invalidate } });
  const form = useForm<MilestoneFormValues, unknown, MilestoneValues>({
    resolver: zodResolver(milestoneSchema(currentYear)),
    defaultValues: {
      year: milestone?.year ?? currentYear,
      title: milestone?.title ?? "",
      description: milestone?.description ?? "",
    },
  });

  async function submit(values: MilestoneValues) {
    try {
      if (milestone === null) {
        await create.mutateAsync({ data: values });
      } else {
        await update.mutateAsync({ id: milestone.id, data: values });
      }
      notify.success(milestone === null ? "Milestone added." : "Milestone saved.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={milestone === null ? "Add milestone" : "Edit milestone"}
      form={form}
      onSubmit={submit}
      submitLabel={milestone === null ? "Add milestone" : "Save"}
    >
      <Field
        variant="number"
        control={form.control}
        name="year"
        label="Year"
        required
        min={1800}
        max={currentYear + 1}
        step={1}
      />
      <Field variant="text" control={form.control} name="title" label="Title" required />
      <Field variant="textarea" control={form.control} name="description" label="Description" />
    </FormDialog>
  );
}
