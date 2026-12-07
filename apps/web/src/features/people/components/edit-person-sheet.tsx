"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { FormSheet } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import type { EmployeeCard, GetEmployeeProfileResponse } from "@/lib/api/generated/model";
import { useUpdateEmployee } from "@/lib/api/generated/people/people";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidatePeople } from "../hooks/use-invalidate-people";
import { toPersonOption } from "../labels";
import {
  editPersonSchema,
  type NewPersonValues,
  noneValue,
  type PersonOutput,
  toUpdateRequest,
} from "../schemas";
import { PersonFormFields } from "./person-form-fields";

function valuesOf(profile: GetEmployeeProfileResponse): NewPersonValues {
  return {
    name: profile.name,
    workEmail: profile.workEmail,
    companyId: profile.companyId,
    departmentId: profile.departmentId ?? noneValue,
    reportingManagerId: profile.reportingManagerId,
    jobTitle: profile.jobTitle,
    joiningDate: profile.joiningDate,
    shiftId: "",
    workType: profile.workType,
    timeType: profile.timeType,
    noticePeriod: profile.noticePeriod,
    workLocation: profile.workLocation,
    gender: profile.gender ?? noneValue,
    dateOfBirth: profile.dateOfBirth,
    nationality: profile.nationality,
    maritalStatus: profile.maritalStatus ?? noneValue,
    phone: profile.phone,
    personalEmail: profile.personalEmail,
    address: profile.address,
    emergencyContactName: profile.emergencyContactName,
    emergencyContactPhone: profile.emergencyContactPhone,
    emergencyContactRelation: profile.emergencyContactRelation,
    sendInvitation: false,
  };
}

// An Admin's edit of a person (02-rules/people.md PPL-04). UI-45 asks for a full page, but the
// route table has no `/admin/employees/[id]/edit`; until the integrator adds it, the same fields
// open in a sheet on the profile.
export function EditPersonSheet({
  profile,
  manager,
  onClose,
}: {
  profile: GetEmployeeProfileResponse;
  manager: EmployeeCard | null;
  onClose: () => void;
}) {
  const invalidate = useInvalidatePeople(profile.id);
  const update = useUpdateEmployee({ mutation: { onSuccess: invalidate } });
  const form = useForm<NewPersonValues, unknown, PersonOutput>({
    resolver: zodResolver(editPersonSchema),
    defaultValues: valuesOf(profile),
  });

  async function submit(values: PersonOutput) {
    try {
      await update.mutateAsync({ id: profile.id, data: toUpdateRequest(values) });
      notify.success("Changes saved.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormSheet
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Edit ${profile.name}`}
      form={form}
      onSubmit={submit}
      submitLabel="Save"
    >
      <PersonFormFields
        form={form}
        mode="edit"
        personId={profile.id}
        manager={manager === null ? null : toPersonOption(manager)}
        managerLocked={!profile.can.changeReportingManager}
      />
    </FormSheet>
  );
}
