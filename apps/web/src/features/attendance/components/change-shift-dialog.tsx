"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { type Control, useForm, useWatch } from "react-hook-form";
import type { z } from "zod";
import { DateField } from "@/components/shared/date-fields";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { PersonMultiPicker, type PersonOption } from "@/components/shared/person-picker";
import { useChangeShift, useListShiftOptions } from "@/lib/api/generated/attendance/attendance";
import {
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import { applyProblemDetails } from "@/lib/api/problem";
import { formatCount } from "@/lib/format";
import { useInvalidateShifts } from "../hooks/use-invalidate-shifts";
import { useDirectorySearch } from "../hooks/use-people-search";
import { type ChangeShiftFormValues, changeShiftSchema, toChangeShiftRequest } from "../schemas";

type ChangeShiftDialogProps = {
  today: string;
  /** Pre-chooses a person, when opened from their shift history. */
  person?: PersonOption;
  onClose: () => void;
};

const targetOptions = [
  { value: "people", label: "Chosen people" },
  { value: "department", label: "Everyone in a department" },
  { value: "company", label: "Everyone in a company" },
];

// A shift from a date for the chosen people, or for everyone currently in a department or a
// company (SHF-20, SHF-22, SHF-23). Each person's earlier shift ends the day before; a later
// change already planned stays.
export function ChangeShiftDialog({ today, person, onClose }: ChangeShiftDialogProps) {
  const invalidate = useInvalidateShifts();
  const change = useChangeShift({ mutation: { onSuccess: invalidate } });
  const shifts = useListShiftOptions();
  const form = useForm<ChangeShiftFormValues, unknown, z.output<typeof changeShiftSchema>>({
    resolver: zodResolver(changeShiftSchema),
    defaultValues: {
      shiftId: "",
      startsOn: today,
      target: "people",
      employeeIds: person === undefined ? [] : [person.id],
      departmentId: "",
      companyId: "",
      note: "",
    },
  });
  const target = useWatch({ control: form.control, name: "target" });

  async function submit(values: z.output<typeof changeShiftSchema>) {
    try {
      const result = await change.mutateAsync({ data: toChangeShiftRequest(values) });
      notify.success(
        `Shift changed for ${formatCount(result.employeeIds.length, "person", "people")}.`,
      );
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title="Change shift"
      form={form}
      onSubmit={submit}
      submitLabel="Change shift"
    >
      <Field
        variant="select"
        control={form.control}
        name="shiftId"
        label="Shift"
        required
        placeholder="Choose a shift"
        options={(shifts.data ?? []).map((s) => ({ value: s.id, label: s.name }))}
      />
      <DateField control={form.control} name="startsOn" label="From" required />
      <Field
        variant="radio-group"
        control={form.control}
        name="target"
        label="For"
        required
        options={targetOptions}
      />
      <TargetField control={form.control} target={target} person={person} />
      <Field variant="textarea" control={form.control} name="note" label="Note" />
    </FormDialog>
  );
}

type TargetFieldProps = {
  control: Control<ChangeShiftFormValues, unknown, z.output<typeof changeShiftSchema>>;
  target: ChangeShiftFormValues["target"];
  person: PersonOption | undefined;
};

// Whom the change is for: chosen people, or a department or company the API expands (SHF-23).
function TargetField({ control, target, person }: TargetFieldProps) {
  const departments = useListDepartmentOptions();
  const companies = useListCompanyOptions();
  const search = useDirectorySearch();
  const [chosen, setChosen] = useState<PersonOption[]>(person === undefined ? [] : [person]);

  return (
    <>
      {target === "people" && (
        <Field
          variant="custom"
          control={control}
          name="employeeIds"
          label="People"
          required
          render={(field, input) => (
            <PersonMultiPicker
              {...input}
              people={search.people}
              onSearch={search.onSearch}
              loading={search.loading}
              value={chosen}
              onChange={(people) => {
                setChosen(people);
                field.onChange(people.map((p) => p.id));
              }}
            />
          )}
        />
      )}
      {target === "department" && (
        <Field
          variant="select"
          control={control}
          name="departmentId"
          label="Department"
          required
          placeholder="Choose a department"
          hint="Everyone in it now whose employment has not ended."
          options={(departments.data ?? []).map((d) => ({ value: d.id, label: d.name }))}
        />
      )}
      {target === "company" && (
        <Field
          variant="select"
          control={control}
          name="companyId"
          label="Company"
          required
          placeholder="Choose a company"
          hint="Everyone in it now whose employment has not ended."
          options={(companies.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
        />
      )}
    </>
  );
}
