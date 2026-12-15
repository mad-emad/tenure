"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { AddIcon } from "@solar-icons/react/linear/add";
import { TrashBinMinimalisticIcon } from "@solar-icons/react/linear/trash-bin-minimalistic";
import { useFieldArray, useForm } from "react-hook-form";
import type { z } from "zod";
import { DateField } from "@/components/shared/date-fields";
import { TimeField } from "@/components/shared/time-field";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { Button } from "@/components/ui/button";
import { IconButton } from "@/components/ui/icon-button";
import { useEditAttendanceDay } from "@/lib/api/generated/attendance/attendance";
import type { DayResponse } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { formatDate } from "@/lib/format";
import { shortTime } from "../attendance-display";
import { useInvalidateAttendance } from "../hooks/use-invalidate-attendance";
import { type EditDayFormValues, editDaySchema } from "../schemas";

type EditDayDialogProps = {
  employeeId: string;
  name: string;
  day: DayResponse;
  onClose: () => void;
};

const kinds = [
  { value: "checkIn", label: "Check-in" },
  { value: "checkOut", label: "Check-out" },
];

// An Admin replaces the punches of one work date, with a reason for the audit log (ATT-40); no
// punches clears the day. The API checks the order and the dates (ATT-41).
export function EditDayDialog({ employeeId, name, day, onClose }: EditDayDialogProps) {
  const invalidate = useInvalidateAttendance();
  const edit = useEditAttendanceDay({ mutation: { onSuccess: invalidate } });
  const form = useForm<EditDayFormValues, unknown, z.output<typeof editDaySchema>>({
    resolver: zodResolver(editDaySchema),
    defaultValues: {
      punches: day.punches.map((p) => ({
        kind: p.kind,
        date: p.localDate,
        time: shortTime(p.localTime),
      })),
      reason: "",
    },
  });
  const punches = useFieldArray({ control: form.control, name: "punches" });

  async function submit(values: z.output<typeof editDaySchema>) {
    try {
      await edit.mutateAsync({ employeeId, date: day.date, data: values });
      notify.success("Day saved.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  const next = punches.fields.at(-1)?.kind === "checkIn" ? "checkOut" : "checkIn";
  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Edit ${formatDate(day.date, "UTC")}`}
      description={`${name}. Remove every punch to clear the day.`}
      form={form}
      onSubmit={submit}
      submitLabel="Save day"
    >
      <ol className="flex flex-col gap-3" aria-label="Punches">
        {punches.fields.map((punch, index) => (
          <li
            key={punch.id}
            className="grid grid-cols-[1fr_auto] items-end gap-2 sm:grid-cols-[8rem_1fr_auto_auto]"
          >
            <Field
              variant="select"
              control={form.control}
              name={`punches.${index}.kind`}
              label="Punch"
              options={kinds}
            />
            <DateField control={form.control} name={`punches.${index}.date`} label="Date" />
            <TimeField control={form.control} name={`punches.${index}.time`} label="Time" />
            <IconButton
              label={`Remove punch ${String(index + 1)}`}
              onClick={() => punches.remove(index)}
            >
              <TrashBinMinimalisticIcon aria-hidden />
            </IconButton>
          </li>
        ))}
      </ol>
      <Button
        variant="outline"
        className="self-start"
        disabled={punches.fields.length >= 20}
        onClick={() => punches.append({ kind: next, date: day.date, time: "" })}
      >
        <AddIcon aria-hidden />
        Add punch
      </Button>
      <Field variant="textarea" control={form.control} name="reason" label="Reason" required />
    </FormDialog>
  );
}
