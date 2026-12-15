"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { type UseFormReturn, useForm } from "react-hook-form";
import type { z } from "zod";
import { MultiSelect } from "@/components/shared/combobox";
import { useDiscardChanges } from "@/components/shared/discard-changes";
import { ErrorState } from "@/components/shared/error-state";
import { Field, FormSection } from "@/components/shared/field";
import { FormActions } from "@/components/shared/form-actions";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { TagColorField } from "@/components/shared/tag-color-field";
import { TimeField } from "@/components/shared/time-field";
import { Checkbox } from "@/components/ui/checkbox";
import { Label } from "@/components/ui/label";
import {
  useCreateShift,
  useGetShift,
  useListHolidaySetOptions,
  useUpdateShift,
} from "@/lib/api/generated/attendance/attendance";
import type { DayOfWeek, ShiftResponse } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { linkClasses } from "@/components/ui/focus";
import { cn } from "@/lib/utils";
import { shortTime, weekFromMonday } from "../attendance-display";
import { useInvalidateShifts } from "../hooks/use-invalidate-shifts";
import { type ShiftFormValues, shiftSchema, toHoursAndMinutes, toShiftRequest } from "../schemas";

const dayLabels: Record<DayOfWeek, string> = {
  monday: "Monday",
  tuesday: "Tuesday",
  wednesday: "Wednesday",
  thursday: "Thursday",
  friday: "Friday",
  saturday: "Saturday",
  sunday: "Sunday",
};

// A new shift starts as Monday to Friday (SHF-05) with no allowance (SHF-04); the other values are
// the "Standard" shift's, which the Admin changes.
function defaults(shift: ShiftResponse | null): ShiftFormValues {
  if (shift === null) {
    return {
      name: "",
      description: "",
      color: "blue",
      startTime: "09:00",
      endTime: "17:00",
      fullDayMinutes: "8:00",
      halfDayMinutes: "4:00",
      shortfallAllowanceMinutes: 0,
      workingDays: ["monday", "tuesday", "wednesday", "thursday", "friday"],
      holidaySetIds: [],
    };
  }
  return {
    name: shift.name,
    description: shift.description,
    color: shift.color,
    startTime: shortTime(shift.startTime),
    endTime: shortTime(shift.endTime),
    fullDayMinutes: toHoursAndMinutes(shift.fullDayMinutes),
    halfDayMinutes: toHoursAndMinutes(shift.halfDayMinutes),
    shortfallAllowanceMinutes: shift.shortfallAllowanceMinutes,
    workingDays: shift.workingDays,
    holidaySetIds: shift.holidaySetIds,
  };
}

type Form = UseFormReturn<ShiftFormValues, unknown, z.output<typeof shiftSchema>>;

function DetailsSection({ form }: { form: Form }) {
  const { control } = form;
  return (
    <FormSection title="Details">
      <Field variant="text" control={control} name="name" label="Name" required />
      <Field
        variant="custom"
        control={control}
        name="color"
        label="Colour"
        render={(field, props) => (
          <TagColorField {...props} value={field.value} onChange={field.onChange} />
        )}
      />
      <Field
        variant="textarea"
        control={control}
        name="description"
        label="Description"
        className="md:col-span-2"
      />
    </FormSection>
  );
}

function HoursSection({ form }: { form: Form }) {
  const { control } = form;
  return (
    <FormSection
      title="Hours"
      description="An end time earlier than the start time makes an overnight shift."
    >
      <TimeField control={control} name="startTime" label="Start" required />
      <TimeField control={control} name="endTime" label="End" required />
      <Field
        variant="text"
        control={control}
        name="fullDayMinutes"
        label="Full-day hours"
        placeholder="8:00"
        hint="Hours and minutes worked that make a full day."
        required
      />
      <Field
        variant="text"
        control={control}
        name="halfDayMinutes"
        label="Half-day minimum"
        placeholder="4:00"
        hint="Hours and minutes worked that make a half day."
        required
      />
      <Field
        variant="number"
        control={control}
        name="shortfallAllowanceMinutes"
        label="Shortfall allowance"
        hint="Minutes a person may fall short of the full-day or half-day hours and still be counted as a full or half day."
        min={0}
        max={180}
        required
      />
    </FormSection>
  );
}

function WorkingDaysSection({ form }: { form: Form }) {
  return (
    <FormSection title="Working days">
      <Field
        variant="custom"
        control={form.control}
        name="workingDays"
        label="Days"
        required
        className="md:col-span-2"
        render={(field, props) => (
          <fieldset {...props} className="flex flex-wrap gap-x-6 gap-y-3">
            {weekFromMonday.map((day) => (
              <div key={day} className="flex items-center gap-2">
                <Checkbox
                  id={`day-${day}`}
                  checked={field.value.includes(day)}
                  onCheckedChange={(checked) =>
                    field.onChange(
                      checked === true
                        ? weekFromMonday.filter((d) => d === day || field.value.includes(d))
                        : field.value.filter((d) => d !== day),
                    )
                  }
                />
                <Label htmlFor={`day-${day}`}>{dayLabels[day]}</Label>
              </div>
            ))}
          </fieldset>
        )}
      />
    </FormSection>
  );
}

function HolidaysSection({ form }: { form: Form }) {
  const holidaySets = useListHolidaySetOptions();
  return (
    <FormSection
      title="Holidays"
      description="The holidays of these sets are days off on this shift."
    >
      <Field
        variant="custom"
        control={form.control}
        name="holidaySetIds"
        label="Holiday sets"
        render={(field, props) => (
          <MultiSelect
            {...props}
            placeholder="Choose holiday sets"
            searchPlaceholder="Search holiday sets"
            emptyText="No holiday set found."
            loading={holidaySets.isPending}
            options={(holidaySets.data ?? []).map((s) => ({ value: s.id, label: s.name }))}
            value={field.value}
            onChange={field.onChange}
          />
        )}
      />
    </FormSection>
  );
}

function ShiftForm({ shift }: { shift: ShiftResponse | null }) {
  const router = useRouter();
  const invalidate = useInvalidateShifts();
  const create = useCreateShift({ mutation: { onSuccess: invalidate } });
  const update = useUpdateShift({ mutation: { onSuccess: invalidate } });
  const form = useForm<ShiftFormValues, unknown, z.output<typeof shiftSchema>>({
    resolver: zodResolver(shiftSchema),
    defaultValues: defaults(shift),
  });
  const discard = useDiscardChanges(form.formState.isDirty, () => router.push(routes.admin.shifts));

  async function submit(values: z.output<typeof shiftSchema>) {
    const data = toShiftRequest(values);
    try {
      await (shift === null
        ? create.mutateAsync({ data })
        : update.mutateAsync({ id: shift.id, data }));
      notify.success(shift === null ? "Shift added." : "Shift saved.");
      router.push(routes.admin.shifts);
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <form
      noValidate
      className="flex flex-col gap-8"
      onSubmit={(event) => void form.handleSubmit(submit)(event)}
    >
      <DetailsSection form={form} />
      <HoursSection form={form} />
      <WorkingDaysSection form={form} />
      <HolidaysSection form={form} />
      <FormActions
        submitLabel={shift === null ? "Add shift" : "Save shift"}
        pending={form.formState.isSubmitting}
        onCancel={discard.cancel}
      />
      {discard.dialog}
    </form>
  );
}

const backLink = (
  <Link href={routes.admin.shifts} className={cn(linkClasses, "text-sm text-primary")}>
    Back to shifts
  </Link>
);

// SHF-08: the edit form says that a change reaches past days too.
const editNote =
  "Changes apply to every day on this shift, including past days. To change the rules from a date onward, create a new shift and assign it from that date.";

function EditShift({ id }: { id: string }) {
  const shift = useGetShift(id);
  if (shift.isPending) {
    return <PageSkeleton />;
  }
  return (
    <Page>
      <PageHeader
        title={shift.data?.name ?? "Edit shift"}
        description={editNote}
        actions={backLink}
      />
      {shift.isError ? (
        <ErrorState variant="page" error={shift.error} onRetry={() => void shift.refetch()} />
      ) : (
        <ShiftForm shift={shift.data} />
      )}
    </Page>
  );
}

// Add or edit a shift on its own page, because the form is long (UI-45).
export function ShiftFormPage({ id }: { id?: string }) {
  if (id !== undefined) {
    return <EditShift id={id} />;
  }
  return (
    <Page>
      <PageHeader title="Add shift" actions={backLink} />
      <ShiftForm shift={null} />
    </Page>
  );
}
