"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import type { AboutResponse } from "@/lib/api/generated/model";
import { useUpdateAbout } from "@/lib/api/generated/organization/organization";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateAbout } from "../hooks/use-invalidate-about";
import { type AboutTextsFormValues, aboutTextsSchema } from "../schemas";

// The three texts of the About page (ORG-41); an empty one is not shown.
export function AboutTextsDialog({
  about,
  onClose,
}: {
  about: AboutResponse;
  onClose: () => void;
}) {
  const invalidate = useInvalidateAbout();
  const update = useUpdateAbout({ mutation: { onSuccess: invalidate } });
  const form = useForm<AboutTextsFormValues>({
    resolver: zodResolver(aboutTextsSchema),
    defaultValues: {
      heroText: about.heroText,
      missionText: about.missionText,
      valuesText: about.valuesText,
    },
  });

  async function submit(values: AboutTextsFormValues) {
    try {
      await update.mutateAsync({ data: values });
      notify.success("About page saved.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title="Edit the About page"
      description="A section left empty is not shown."
      form={form}
      onSubmit={submit}
      submitLabel="Save"
    >
      <Field variant="textarea" control={form.control} name="heroText" label="Introduction" />
      <Field variant="textarea" control={form.control} name="missionText" label="Mission" />
      <Field
        variant="textarea"
        control={form.control}
        name="valuesText"
        label="Values"
        hint="One value per line."
      />
    </FormDialog>
  );
}
