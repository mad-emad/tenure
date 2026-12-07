"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import type { z } from "zod";
import { DateField } from "@/components/shared/date-fields";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { PersonMultiPicker, type PersonOption } from "@/components/shared/person-picker";
import { useChangeShift, useListShiftOptions } from "@/lib/api/generated/attendance/attendance";
import { applyProblemDetails } from "@/lib/api/problem";
import { formatCount } from "@/lib/format";
import { monthRange } from "../attendance-display";
import { useInvalidateShifts } from "../hooks/use-invalidate-shifts";
import { usePeopleSearch } from "../hooks/use-people-search";
import { type ChangeShiftFormValues, changeShiftSchema } from "../schemas";

type ChangeShiftDialogProps = {
  today: string;
  /** Pre-chooses a person, when opened from their shift history. */
  person?: PersonOption;
  onClose: () => void;
};

// A shift from a date for the chosen people (SHF-20, SHF-22). Each person's earlier shift ends
// the day before; a later change already planned stays.
export function ChangeShiftDialog({ today, person, onClose }: ChangeShiftDialogProps) {
  const invalidate = useInvalidateShifts();
  const change = useChangeShift({ mutation: { onSuccess: invalidate } });
  const shifts = useListShiftOptions();
  const search = usePeopleSearch(monthRange(today));
  const [chosen, setChosen] = useState<PersonOption[]>(person === undefined ? [] : [person]);
  const form = useForm<ChangeShiftFormValues, unknown, z.output<typeof changeShiftSchema>>({
    resolver: zodResolver(changeShiftSchema),
    defaultValues: {
      shiftId: "",
      startsOn: today,
      employeeIds: person === undefined ? [] : [person.id],
      note: "",
    },
  });

  async function submit(values: z.output<typeof changeShiftSchema>) {
    try {
      const result = await change.mutateAsync({ data: values });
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
        variant="custom"
        control={form.control}
        name="employeeIds"
        label="People"
        required
        render={(field, control) => (
          <PersonMultiPicker
            {...control}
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
      <Field variant="textarea" control={form.control} name="note" label="Note" />
    </FormDialog>
  );
}
