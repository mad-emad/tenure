"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { useDiscardChanges } from "@/components/shared/discard-changes";
import { FormActions } from "@/components/shared/form-actions";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { useCreateEmployee } from "@/lib/api/generated/people/people";
import { applyProblemDetails } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useInvalidatePeople } from "../hooks/use-invalidate-people";
import { type NewPersonValues, newPersonSchema, noneValue, type PersonOutput } from "../schemas";
import { type IssuedLink, LinkDeliveryDialog } from "./link-delivery-dialog";
import { PersonFormFields } from "./person-form-fields";

/** A new person's form: nothing chosen yet, invited at once (PPL-30, PPL-40). */
const newPersonDefaults: NewPersonValues = {
  name: "",
  workEmail: "",
  companyId: "",
  departmentId: noneValue,
  reportingManagerId: null,
  jobTitle: "",
  joiningDate: "",
  shiftId: "",
  workType: "permanent",
  timeType: "fullTime",
  noticePeriod: "none",
  workLocation: "",
  gender: noneValue,
  dateOfBirth: null,
  nationality: "",
  maritalStatus: noneValue,
  phone: "",
  personalEmail: "",
  address: "",
  emergencyContactName: "",
  emergencyContactPhone: "",
  emergencyContactRelation: "",
  sendInvitation: true,
};

// "Add person" (02-rules/people.md PPL-30, PPL-40): a long form, so a full page (UI-45). Without
// email the invitation link is shown once before the person's page opens (PPL-22).
export function PersonFormPage() {
  const router = useRouter();
  const invalidate = useInvalidatePeople();
  const create = useCreateEmployee({ mutation: { onSuccess: invalidate } });
  const [issued, setIssued] = useState<{ id: string; link: IssuedLink } | null>(null);
  const form = useForm({
    resolver: zodResolver(newPersonSchema),
    defaultValues: newPersonDefaults,
  });
  const discard = useDiscardChanges(form.formState.isDirty, () =>
    router.push(routes.admin.employees),
  );

  async function submit(values: PersonOutput) {
    try {
      const created = await create.mutateAsync({ data: values });
      notify.success("Person added.");
      const link = created.invitation?.link ?? null;
      if (link === null) {
        router.push(routes.person(created.id));
      } else {
        const expiresAt = created.invitation?.expiresAt ?? null;
        setIssued({ id: created.id, link: { name: values.name, link, expiresAt } });
      }
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <Page>
      <PageHeader title="Add person" />
      <form
        noValidate
        className="flex flex-col gap-8"
        onSubmit={(event) => void form.handleSubmit(submit)(event)}
      >
        <PersonFormFields form={form} mode="new" manager={null} />
        <FormActions
          submitLabel="Add person"
          pending={form.formState.isSubmitting}
          onCancel={discard.cancel}
        />
        {discard.dialog}
      </form>
      {issued !== null && (
        <LinkDeliveryDialog
          title="Invitation link"
          links={[issued.link]}
          onClose={() => router.push(routes.person(issued.id))}
        />
      )}
    </Page>
  );
}
