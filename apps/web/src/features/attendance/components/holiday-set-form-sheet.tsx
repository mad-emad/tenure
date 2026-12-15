"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { AddIcon } from "@solar-icons/react/linear/add";
import { TrashBinMinimalisticIcon } from "@solar-icons/react/linear/trash-bin-minimalistic";
import { type UseFormReturn, useFieldArray, useForm } from "react-hook-form";
import type { z } from "zod";
import { MultiSelect } from "@/components/shared/combobox";
import { DateField } from "@/components/shared/date-fields";
import { ErrorState } from "@/components/shared/error-state";
import { Field } from "@/components/shared/field";
import { FormSheet } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { Button } from "@/components/ui/button";
import { IconButton } from "@/components/ui/icon-button";
import { Sheet, SheetContent, SheetTitle } from "@/components/ui/sheet";
import { Skeleton } from "@/components/ui/skeleton";
import {
  useCreateHolidaySet,
  useGetHolidaySet,
  useListShiftOptions,
  useUpdateHolidaySet,
} from "@/lib/api/generated/attendance/attendance";
import type { HolidaySetResponse } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateShifts } from "../hooks/use-invalidate-shifts";
import { type HolidaySetFormValues, holidaySetSchema } from "../schemas";

type HolidaySetFormProps = { set: HolidaySetResponse | null; onClose: () => void };

type Form = UseFormReturn<HolidaySetFormValues, unknown, z.output<typeof holidaySetSchema>>;

function defaults(set: HolidaySetResponse | null): HolidaySetFormValues {
  return {
    name: set?.name ?? "",
    description: set?.description ?? "",
    payMultiplier: set?.payMultiplier ?? 1,
    holidays: (set?.holidays ?? []).map((h) => ({ date: h.date, name: h.name })),
    shiftIds: set?.shiftIds ?? [],
  };
}

function ShiftsField({ form }: { form: Form }) {
  const shifts = useListShiftOptions();
  return (
    <Field
      variant="custom"
      control={form.control}
      name="shiftIds"
      label="Shifts"
      render={(field, props) => (
        <MultiSelect
          {...props}
          placeholder="Choose shifts"
          searchPlaceholder="Search shifts"
          emptyText="No shift found."
          loading={shifts.isPending}
          options={(shifts.data ?? []).map((s) => ({ value: s.id, label: s.name }))}
          value={field.value}
          onChange={field.onChange}
        />
      )}
    />
  );
}

// The set's dates; a date given twice (SHF-30) is an error of the list, not of one row.
function HolidayRows({ form }: { form: Form }) {
  const { control } = form;
  const holidays = useFieldArray({ control, name: "holidays" });
  const listErrors = form.formState.errors.holidays;
  const listError = listErrors?.root?.message ?? listErrors?.message;
  return (
    <fieldset className="flex flex-col gap-3">
      <legend className="mb-2 text-sm font-medium">Holidays</legend>
      {holidays.fields.map((holiday, index) => (
        <div
          key={holiday.id}
          className="grid grid-cols-[1fr_auto] items-end gap-2 sm:grid-cols-[10rem_1fr_auto]"
        >
          <DateField control={control} name={`holidays.${index}.date`} label="Date" />
          <Field
            variant="text"
            control={control}
            name={`holidays.${index}.name`}
            label="Name"
            className="col-span-2 row-start-2 sm:col-span-1 sm:row-start-auto"
          />
          <IconButton
            label={`Remove holiday ${String(index + 1)}`}
            className="row-start-1 sm:row-start-auto"
            onClick={() => holidays.remove(index)}
          >
            <TrashBinMinimalisticIcon aria-hidden />
          </IconButton>
        </div>
      ))}
      {listError === undefined ? null : (
        <p role="alert" className="text-sm text-danger-foreground">
          {listError}
        </p>
      )}
      <Button
        variant="outline"
        className="self-start"
        disabled={holidays.fields.length >= 200}
        onClick={() => holidays.append({ date: "", name: "" })}
      >
        <AddIcon aria-hidden />
        Add holiday
      </Button>
    </fieldset>
  );
}

// The whole set is saved at once, holidays included (SHF-32); the links to shifts are edited here
// as well as on the shift form (SHF-31).
function HolidaySetForm({ set, onClose }: HolidaySetFormProps) {
  const invalidate = useInvalidateShifts();
  const create = useCreateHolidaySet({ mutation: { onSuccess: invalidate } });
  const update = useUpdateHolidaySet({ mutation: { onSuccess: invalidate } });
  const form = useForm<HolidaySetFormValues, unknown, z.output<typeof holidaySetSchema>>({
    resolver: zodResolver(holidaySetSchema),
    defaultValues: defaults(set),
  });

  async function submit(values: z.output<typeof holidaySetSchema>) {
    try {
      await (set === null
        ? create.mutateAsync({ data: values })
        : update.mutateAsync({ id: set.id, data: values }));
      notify.success(set === null ? "Holiday set added." : "Holiday set saved.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormSheet
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={set === null ? "Add holiday set" : "Edit holiday set"}
      form={form}
      onSubmit={submit}
      submitLabel={set === null ? "Add holiday set" : "Save"}
    >
      <Field variant="text" control={form.control} name="name" label="Name" required />
      <Field variant="textarea" control={form.control} name="description" label="Description" />
      <Field
        variant="number"
        control={form.control}
        name="payMultiplier"
        label="Pay multiplier"
        hint="Hours worked on these holidays are paid at this multiple, from 1.00 to 10.00."
        min={1}
        max={10}
        step={0.01}
        required
      />
      <ShiftsField form={form} />
      <HolidayRows form={form} />
    </FormSheet>
  );
}

/** Adds a holiday set, or loads one with its holidays and edits it. */
export function HolidaySetFormSheet({ id, onClose }: { id: string | null; onClose: () => void }) {
  const set = useGetHolidaySet(id ?? "", { query: { enabled: id !== null } });
  if (id === null) {
    return <HolidaySetForm set={null} onClose={onClose} />;
  }
  if (set.data !== undefined) {
    return <HolidaySetForm set={set.data} onClose={onClose} />;
  }
  return (
    <Sheet open onOpenChange={(open) => (open ? undefined : onClose())}>
      <SheetContent>
        <SheetTitle className="p-6">Edit holiday set</SheetTitle>
        <div className="px-6">
          {set.isError ? (
            <ErrorState error={set.error} onRetry={() => void set.refetch()} />
          ) : (
            <Skeleton className="h-64 w-full" />
          )}
        </div>
      </SheetContent>
    </Sheet>
  );
}
