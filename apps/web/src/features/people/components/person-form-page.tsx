"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useQueryClient } from "@tanstack/react-query";
import { type ReactNode } from "react";
import {
  useHireCandidate,
  getListCandidatesQueryKey,
  getGetCandidateQueryKey,
} from "@/lib/api/generated/hiring/hiring";
import type { CandidateDetailResponse } from "@/lib/api/generated/model";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { useDiscardChanges } from "@/components/shared/discard-changes";
import { FormActions } from "@/components/shared/form-actions";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { useCreateEmployee } from "@/lib/api/generated/people/people";
import { ApiError, applyProblemDetails } from "@/lib/api/problem";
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
function initialValues(candidate?: CandidateDetailResponse): NewPersonValues {
  const offer = candidate?.offer;
  if (!candidate || !offer) return newPersonDefaults;
  return {
    ...newPersonDefaults,
    name: candidate.name,
    workEmail: candidate.email,
    phone: candidate.phone,
    jobTitle: offer.jobTitle,
    companyId: offer.company.id,
    departmentId: offer.department?.id ?? noneValue,
    joiningDate: offer.joiningDate,
    workType: offer.workType,
    timeType: offer.timeType,
  };
}
// Hired by another Admin meanwhile (HIRE-44): reload the candidate, which closes the hire form,
// so a toast carries the refusal (X-43). Returns whether it handled the error.
function useHiredMeanwhile(candidate: CandidateDetailResponse | undefined) {
  const client = useQueryClient();
  return async (error: unknown) => {
    const changed =
      error instanceof ApiError && error.status === 409 && error.code === "common.state_changed";
    if (candidate === undefined || !changed) return false;
    notify.problem(error);
    await Promise.all(
      [getGetCandidateQueryKey(candidate.id), getListCandidatesQueryKey()].map((queryKey) =>
        client.invalidateQueries({ queryKey }),
      ),
    );
    return true;
  };
}
type PersonFormProps = {
  candidate?: CandidateDetailResponse;
  pay?: ReactNode;
  onCancel?: () => void;
};
export function PersonFormPage({ candidate, pay, onCancel }: PersonFormProps) {
  const client = useQueryClient();
  const hire = useHireCandidate();
  const hiredMeanwhile = useHiredMeanwhile(candidate);
  const title = candidate ? "Hire candidate" : "Add person";
  const router = useRouter();
  const invalidate = useInvalidatePeople();
  const create = useCreateEmployee({ mutation: { onSuccess: invalidate } });
  const [issued, setIssued] = useState<{ id: string; link: IssuedLink } | null>(null);
  const form = useForm({
    resolver: zodResolver(newPersonSchema),
    defaultValues: initialValues(candidate),
  });
  const discard = useDiscardChanges(
    form.formState.isDirty,
    onCancel ??
      (() =>
        router.push(candidate ? routes.admin.candidate(candidate.id) : routes.admin.employees)),
  );

  async function submit(values: PersonOutput) {
    try {
      const result = candidate
        ? await hire.mutateAsync({ id: candidate.id, data: values })
        : await create.mutateAsync({ data: values });
      const created = {
        id: "employeeId" in result ? result.employeeId : result.id,
        invitation: result.invitation,
      };
      if (candidate) {
        await Promise.all([
          invalidate(),
          client.invalidateQueries({ queryKey: getListCandidatesQueryKey() }),
          client.invalidateQueries({
            queryKey: getGetCandidateQueryKey(candidate.id),
            refetchType: "none",
          }),
        ]);
      }
      notify.success("Person added.");
      const link = created.invitation?.link ?? null;
      if (link === null) {
        router.push(routes.person(created.id));
      } else {
        const expiresAt = created.invitation?.expiresAt ?? null;
        setIssued({ id: created.id, link: { name: values.name, link, expiresAt } });
      }
    } catch (error) {
      if (!(await hiredMeanwhile(error))) applyProblemDetails(form, error);
    }
  }

  return (
    <Page>
      <PageHeader title={title} />
      <form
        noValidate
        className="flex flex-col gap-8"
        onSubmit={(event) => void form.handleSubmit(submit)(event)}
      >
        {pay}
        <PersonFormFields form={form} mode="new" manager={null} />
        <FormActions
          submitLabel={title}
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
