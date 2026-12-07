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
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { useMarkFullDay } from "@/lib/api/generated/attendance/attendance";
import type { MarkFullDayResponse } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { formatCount, formatDate } from "@/lib/format";
import { skipReasonText, monthRange } from "../attendance-display";
import { useInvalidateAttendance } from "../hooks/use-invalidate-attendance";
import { usePeopleSearch } from "../hooks/use-people-search";
import { type MarkFullDayFormValues, markFullDaySchema } from "../schemas";

function Results({ result, onClose }: { result: MarkFullDayResponse; onClose: () => void }) {
  const marked = result.results.filter((r) => r.marked).length;
  const skipped = result.results.filter((r) => r.skipped !== null);
  return (
    <Dialog open onOpenChange={(open) => (open ? undefined : onClose())}>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>{formatDate(result.date, "UTC")}</DialogTitle>
          <DialogDescription>
            {formatCount(marked, "person marked", "people marked")} for a full day.
          </DialogDescription>
        </DialogHeader>
        {skipped.length === 0 ? null : (
          <ul className="flex flex-col gap-2 text-sm" aria-label="Skipped">
            {skipped.map((r) => (
              <li key={r.employeeId} className="flex justify-between gap-4">
                <span className="font-medium">{r.name}</span>
                <span className="text-muted-foreground">
                  {r.skipped === null ? null : skipReasonText(r.skipped)}
                </span>
              </li>
            ))}
          </ul>
        )}
        <Button className="self-end" onClick={onClose}>
          Done
        </Button>
      </DialogContent>
    </Dialog>
  );
}

// "Mark full day" (ATT-42): the shift's hours for each chosen person on one date, skipping and
// naming those it does not apply to. The API decides who is skipped and why.
export function MarkFullDayDialog({ today, onClose }: { today: string; onClose: () => void }) {
  const invalidate = useInvalidateAttendance();
  const mark = useMarkFullDay({ mutation: { onSuccess: invalidate } });
  const [result, setResult] = useState<MarkFullDayResponse | null>(null);
  const [chosen, setChosen] = useState<PersonOption[]>([]);
  const search = usePeopleSearch(monthRange(today));
  const form = useForm<MarkFullDayFormValues, unknown, z.output<typeof markFullDaySchema>>({
    resolver: zodResolver(markFullDaySchema),
    defaultValues: { date: today, employeeIds: [], replaceExisting: false },
  });

  async function submit(values: z.output<typeof markFullDaySchema>) {
    try {
      setResult(await mark.mutateAsync({ data: values }));
      notify.success("Full days marked.");
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  if (result !== null) {
    return <Results result={result} onClose={onClose} />;
  }
  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title="Mark full day"
      description="Records the shift's full hours for each person. People on leave, on a holiday or with check-ins are skipped."
      form={form}
      onSubmit={submit}
      submitLabel="Mark full day"
    >
      <DateField control={form.control} name="date" label="Date" max={today} required />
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
      <Field
        variant="switch"
        control={form.control}
        name="replaceExisting"
        label="Replace existing check-ins"
      />
    </FormDialog>
  );
}
