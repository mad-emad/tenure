"use client";
import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm, type Control } from "react-hook-form";
import type { z } from "zod";
import { FormDialog } from "@/components/shared/form-dialog";
import { Field } from "@/components/shared/field";
import { DateField } from "@/components/shared/date-fields";
import { type PersonOption, PersonPicker } from "@/components/shared/person-picker";
import { useListDirectory } from "@/lib/api/generated/people/people";
import { useSession } from "@/lib/session/session-provider";
import {
  useFileTermination,
  useFileResignation,
  useUpdateExit,
} from "@/lib/api/generated/exits/exits";
import type { ExitDetailResponse } from "@/lib/api/generated/model";
import { applyProblemDetails, refreshOnStateChanged } from "@/lib/api/problem";
import { exitSchema } from "../schemas";
import { useInvalidateExits } from "../hooks/use-invalidate-exits";

type Values = z.infer<typeof exitSchema>;
type Props = {
  record?: ExitDetailResponse;
  termination: boolean;
  close: () => void;
  onSaved?: (id: string) => void;
};
function EmployeeField({ control }: { control: Control<Values> }) {
  const { user } = useSession();
  const [q, setQ] = useState("");
  const [chosen, setChosen] = useState<PersonOption | null>(null);
  const directory = useListDirectory({ q, pageSize: 25 });
  const people = (directory.data?.items ?? [])
    .filter((person) => person.id !== user.employeeId)
    .map((person) => ({
      id: person.id,
      displayName: person.name,
      pictureUrl: person.pictureUrl,
      secondary: person.jobTitle,
    }));
  return (
    <Field
      control={control}
      variant="custom"
      label="Employee"
      name="employeeId"
      required
      render={(field, props) => (
        <PersonPicker
          {...props}
          onSearch={setQ}
          loading={directory.isFetching}
          people={people}
          value={chosen}
          onChange={(person) => {
            setChosen(person);
            field.onChange(person?.id ?? "");
          }}
        />
      )}
    />
  );
}
function useExitForm({ record, termination, close, onSaved }: Props) {
  const form = useForm<Values>({
    resolver: zodResolver(exitSchema),
    defaultValues: {
      employeeId: record?.employee.id ?? "",
      reason: record?.reason ?? "",
      lastWorkingDate: record?.lastWorkingDate ?? "",
      discussedWithEmployee: record?.discussedWithEmployee ?? null,
    },
  });
  const resign = useFileResignation(),
    terminate = useFileTermination(),
    update = useUpdateExit();
  const refresh = useInvalidateExits();
  async function submit(values: Values) {
    const { employeeId, lastWorkingDate, reason, discussedWithEmployee } = values;
    if (termination && !employeeId) {
      form.setError("employeeId", { message: "Choose an employee." });
      return;
    }
    if (termination && discussedWithEmployee === null) {
      form.setError("discussedWithEmployee", { message: "Choose yes or no." });
      return;
    }
    const data = {
      lastWorkingDate,
      reason,
      discussedWithEmployee: termination ? discussedWithEmployee : null,
    };
    try {
      const saved = record
        ? await update.mutateAsync({ id: record.id, data })
        : termination
          ? await terminate.mutateAsync({ data: { ...data, employeeId } })
          : await resign.mutateAsync({ data: { lastWorkingDate, reason } });
      await refresh(saved.id, saved.employee.id);
      close();
      onSaved?.(saved.id);
    } catch (error) {
      if (record) refreshOnStateChanged(error, () => refresh(record.id, record.employee.id));
      applyProblemDetails(form, error);
    }
  }
  return { form, submit };
}
export function ExitForm(props: Props) {
  const { record, termination, close } = props;
  const { form, submit } = useExitForm(props);
  const title = termination ? "File termination" : "Submit resignation";
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      title={record ? "Edit exit request" : title}
      form={form}
      onSubmit={submit}
      submitLabel={record ? "Save changes" : title}
      description="The employee remains employed through the last working day. If no other eligible admin can decide, the request is approved automatically."
    >
      {termination && !record ? <EmployeeField control={form.control} /> : null}
      <DateField control={form.control} name="lastWorkingDate" label="Last working day" required />
      <Field control={form.control} name="reason" label="Reason" variant="textarea" required />
      {termination ? (
        <Field
          control={form.control}
          name="discussedWithEmployee"
          variant="custom"
          label="Discussed with the employee?"
          required
          render={(field, control) => (
            <div {...control} className="flex gap-4">
              {[true, false].map((value) => (
                <label className="flex items-center gap-2" key={String(value)}>
                  <input
                    type="radio"
                    name={field.name}
                    checked={field.value === value}
                    onChange={() => field.onChange(value)}
                  />
                  {value ? "Yes" : "No"}
                </label>
              ))}
            </div>
          )}
        />
      ) : null}
    </FormDialog>
  );
}
