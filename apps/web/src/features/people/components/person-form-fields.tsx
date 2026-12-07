"use client";

import { useState } from "react";
import type { UseFormReturn } from "react-hook-form";
import { DateField } from "@/components/shared/date-fields";
import { Field, FormSection } from "@/components/shared/field";
import { type PersonOption, PersonPicker } from "@/components/shared/person-picker";
import {
  NoticePeriod,
  NullableOfGender,
  NullableOfMaritalStatus,
  TimeType,
  WorkType,
} from "@/lib/api/generated/model";
import { useListShiftOptions } from "@/lib/api/generated/attendance/attendance";
import {
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import { useListDirectory } from "@/lib/api/generated/people/people";
import {
  demoPersonNote,
  genderLabels,
  maritalStatusLabels,
  noticePeriodLabels,
  optionsOf,
  timeTypeLabels,
  toPersonOption,
  workTypeLabels,
} from "../labels";
import { type NewPersonValues, noneValue, type PersonOutput } from "../schemas";

const none = { value: noneValue, label: "None" };

export type PersonForm = UseFormReturn<NewPersonValues, unknown, PersonOutput>;

/**
 * The reporting-manager picker, searching the directory (PPL-60); the form keeps the id.
 * `excludeIds` are people who cannot be the manager here, such as the person themself.
 */
export function ManagerPicker({
  value,
  initial,
  onChange,
  label,
  excludeIds,
  disabled,
}: {
  value: string | null;
  initial: PersonOption | null;
  onChange: (id: string | null) => void;
  label: string;
  excludeIds: string[];
  disabled?: boolean;
}) {
  const [query, setQuery] = useState("");
  const [picked, setPicked] = useState<PersonOption | null>(initial);
  const people = useListDirectory({ q: query, pageSize: 10 });
  const options = (people.data?.items ?? [])
    .filter((card) => !excludeIds.includes(card.id))
    .map(toPersonOption);
  return (
    <PersonPicker
      aria-label={label}
      value={value === null || value === "" || value === noneValue ? null : picked}
      people={options}
      loading={people.isFetching}
      onSearch={setQuery}
      placeholder="No manager"
      disabled={disabled}
      onChange={(person) => {
        setPicked(person);
        onChange(person?.id ?? null);
      }}
    />
  );
}

// The fields of the person record (02-rules/people.md PPL-02), shared by "Add person" and an Admin's
// edit. Work email, shift and the invitation are only for a new person (PPL-30); a changed work
// email and shift have their own actions (PPL-05, SHF-24).
// `managerLocked` is set when the API's `changeReportingManager` flag is off (DEMO-22).
export function PersonFormFields({
  form,
  mode,
  personId,
  manager,
  managerLocked = false,
}: {
  form: PersonForm;
  mode: "new" | "edit";
  personId?: string;
  manager: PersonOption | null;
  managerLocked?: boolean;
}) {
  return (
    <>
      <WorkSection
        form={form}
        mode={mode}
        personId={personId}
        manager={manager}
        managerLocked={managerLocked}
      />
      <PersonalSection form={form} />
      <ContactSections form={form} />
      {mode === "new" && (
        <Field
          variant="checkbox"
          control={form.control}
          name="sendInvitation"
          label="Send invitation now"
        />
      )}
    </>
  );
}

function WorkSection({
  form,
  mode,
  personId,
  manager,
  managerLocked,
}: {
  form: PersonForm;
  mode: "new" | "edit";
  personId?: string;
  manager: PersonOption | null;
  managerLocked: boolean;
}) {
  const { control } = form;
  const { companies, shifts, departmentOptions } = useWorkOptions(mode);

  return (
    <FormSection title="Work">
      <Field variant="text" control={control} name="name" label="Full name" required />
      {mode === "new" && (
        <Field
          variant="text"
          type="email"
          control={control}
          name="workEmail"
          label="Work email"
          hint="The person signs in with this address."
          required
        />
      )}
      <Field
        variant="select"
        control={control}
        name="companyId"
        label="Company"
        options={companies}
        required
      />
      <Field
        variant="select"
        control={control}
        name="departmentId"
        label="Department"
        options={departmentOptions}
      />
      <Field variant="text" control={control} name="jobTitle" label="Job title" />
      <Field
        variant="custom"
        control={control}
        name="reportingManagerId"
        label="Reporting manager"
        hint={managerLocked ? demoPersonNote : undefined}
        disabled={managerLocked}
        render={(field) => (
          <ManagerPicker
            label="Reporting manager"
            value={typeof field.value === "string" ? field.value : null}
            initial={manager}
            excludeIds={personId === undefined ? [] : [personId]}
            disabled={managerLocked}
            onChange={field.onChange}
          />
        )}
      />
      <DateField control={control} name="joiningDate" label="Joining date" required />
      {mode === "new" && (
        <Field
          variant="select"
          control={control}
          name="shiftId"
          label="Shift"
          options={shifts}
          hint="The shift from the joining date."
          required
        />
      )}
      <EmploymentFields form={form} />
    </FormSection>
  );
}

// The choices of the Work section: companies, departments with "None", and for a new person the
// shifts (the options endpoints of Organization and Attendance).
function useWorkOptions(mode: "new" | "edit") {
  const companyOptions = useListCompanyOptions();
  const shiftOptions = useListShiftOptions({ query: { enabled: mode === "new" } });
  const departments = useListDepartmentOptions();
  const companies = (companyOptions.data ?? []).map((c) => ({ value: c.id, label: c.name }));
  const shifts = (shiftOptions.data ?? []).map((s) => ({ value: s.id, label: s.name }));
  const departmentOptions = [
    none,
    ...(departments.data ?? []).map((d) => ({ value: d.id, label: d.name })),
  ];
  return { companies, shifts, departmentOptions };
}

function EmploymentFields({ form }: { form: PersonForm }) {
  const { control } = form;
  return (
    <>
      <Field
        variant="select"
        control={control}
        name="workType"
        label="Work type"
        options={optionsOf(WorkType, workTypeLabels)}
      />
      <Field
        variant="select"
        control={control}
        name="timeType"
        label="Time type"
        options={optionsOf(TimeType, timeTypeLabels)}
      />
      <Field
        variant="select"
        control={control}
        name="noticePeriod"
        label="Notice period"
        options={optionsOf(NoticePeriod, noticePeriodLabels)}
      />
      <Field variant="text" control={control} name="workLocation" label="Work location" />
    </>
  );
}

function PersonalSection({ form }: { form: PersonForm }) {
  const { control } = form;
  return (
    <FormSection title="Personal">
      <Field
        variant="select"
        control={control}
        name="gender"
        label="Gender"
        options={[none, ...optionsOf(NullableOfGender, genderLabels)]}
      />
      <DateField control={control} name="dateOfBirth" label="Date of birth" />
      <Field variant="text" control={control} name="nationality" label="Nationality" />
      <Field
        variant="select"
        control={control}
        name="maritalStatus"
        label="Marital status"
        options={[none, ...optionsOf(NullableOfMaritalStatus, maritalStatusLabels)]}
      />
    </FormSection>
  );
}

function ContactSections({ form }: { form: PersonForm }) {
  const { control } = form;
  return (
    <>
      <FormSection title="Contact">
        <Field variant="text" type="tel" control={control} name="phone" label="Phone" />
        <Field
          variant="text"
          type="email"
          control={control}
          name="personalEmail"
          label="Personal email"
        />
        <Field variant="textarea" control={control} name="address" label="Address" />
      </FormSection>
      <FormSection title="Emergency contact">
        <Field variant="text" control={control} name="emergencyContactName" label="Name" />
        <Field
          variant="text"
          type="tel"
          control={control}
          name="emergencyContactPhone"
          label="Phone"
        />
        <Field
          variant="text"
          control={control}
          name="emergencyContactRelation"
          label="Relationship"
        />
      </FormSection>
    </>
  );
}
