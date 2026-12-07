"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { type Control, useForm } from "react-hook-form";
import { DateField } from "@/components/shared/date-fields";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import type {
  GetEmployeeProfileResponse,
  ReactivateEmployeeRequest,
} from "@/lib/api/generated/model";
import { useListShiftOptions } from "@/lib/api/generated/attendance/attendance";
import {
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import { useReactivateEmployee } from "@/lib/api/generated/people/people";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidatePeople } from "../hooks/use-invalidate-people";
import { noneValue, type ReactivateValues, reactivateSchema } from "../schemas";
import type { IssuedLink } from "./link-delivery-dialog";
import { ManagerPicker } from "./person-form-fields";

function ReactivateFields({
  control,
  personId,
}: {
  control: Control<ReactivateValues>;
  personId: string;
}) {
  const companies = useListCompanyOptions();
  const shifts = useListShiftOptions();
  const departments = useListDepartmentOptions();
  return (
    <>
      <DateField control={control} name="joiningDate" label="New joining date" required />
      <Field
        variant="select"
        control={control}
        name="shiftId"
        label="Shift"
        options={(shifts.data ?? []).map((s) => ({ value: s.id, label: s.name }))}
        required
      />
      <Field
        variant="select"
        control={control}
        name="companyId"
        label="Company"
        options={(companies.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
        required
      />
      <Field
        variant="select"
        control={control}
        name="departmentId"
        label="Department"
        options={[
          { value: noneValue, label: "None" },
          ...(departments.data ?? []).map((d) => ({ value: d.id, label: d.name })),
        ]}
      />
      <Field variant="text" control={control} name="jobTitle" label="Job title" />
      <Field
        variant="custom"
        control={control}
        name="reportingManagerId"
        label="Reporting manager"
        render={(field) => (
          <ManagerPicker
            label="Reporting manager"
            value={typeof field.value === "string" ? field.value : null}
            initial={null}
            excludeIds={[personId]}
            onChange={field.onChange}
          />
        )}
      />
    </>
  );
}

/** "Reactivate" an Ended person (PPL-85); without email the new invitation link is shown. */
export function ReactivateDialog({
  profile,
  onClose,
  onLink,
}: {
  profile: GetEmployeeProfileResponse;
  onClose: () => void;
  onLink: (link: IssuedLink) => void;
}) {
  const invalidate = useInvalidatePeople(profile.id);
  const reactivate = useReactivateEmployee({ mutation: { onSuccess: invalidate } });
  const form = useForm({
    resolver: zodResolver(reactivateSchema),
    defaultValues: {
      joiningDate: "",
      shiftId: "",
      companyId: profile.companyId,
      departmentId: profile.departmentId ?? noneValue,
      jobTitle: profile.jobTitle,
      reportingManagerId: null,
    } satisfies ReactivateValues,
  });
  async function submit(values: ReactivateEmployeeRequest) {
    try {
      const result = await reactivate.mutateAsync({ id: profile.id, data: values });
      notify.success("Person reactivated.");
      const link = result.invitation?.link ?? null;
      onClose();
      if (link !== null) {
        onLink({ name: profile.name, link, expiresAt: result.invitation?.expiresAt ?? null });
      }
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }
  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Reactivate ${profile.name}`}
      description="The person keeps their employee number, work email and records."
      form={form}
      onSubmit={submit}
      submitLabel="Reactivate"
    >
      <ReactivateFields control={form.control} personId={profile.id} />
    </FormDialog>
  );
}
