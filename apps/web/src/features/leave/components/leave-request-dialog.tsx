"use client";

import { CalendarSearchIcon } from "@solar-icons/react/linear/calendar-search";
import { zodResolver } from "@hookform/resolvers/zod";
import { useRouter } from "next/navigation";
import { useEffect, useId, useState } from "react";
import { type UseFormReturn, useForm, useWatch } from "react-hook-form";
import { DateField } from "@/components/shared/date-fields";
import { Field } from "@/components/shared/field";
import { FormSheet } from "@/components/shared/form-dialog";
import { DateText, Duration } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { Button } from "@/components/ui/button";
import { OptionSelect } from "@/components/ui/select";
import { usePreviewLeaveRequest, useSubmitLeaveRequest } from "@/lib/api/generated/leave/leave";
import {
  DayHalf,
  type LeavePolicyBalance,
  type PreviewLeaveRequestResponse,
} from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useInvalidateLeave } from "../hooks/use-invalidate-leave";
import { leaveRequestSchema, type LeaveRequestValues, withinRange } from "../schemas";

// A day of the request is taken whole or as one half; "full" means no half is sent.
const halves = [
  { value: "full", label: "Full day" },
  { value: DayHalf.morning, label: "Morning" },
  { value: DayHalf.afternoon, label: "Afternoon" },
];

function PreviewDays({
  preview,
  values,
  onChange,
}: {
  preview: PreviewLeaveRequestResponse;
  values: LeaveRequestValues["portions"];
  onChange: (portions: LeaveRequestValues["portions"]) => void;
}) {
  const headingId = useId();
  const fieldPrefix = useId();
  return (
    <section aria-labelledby={headingId} className="grid gap-3">
      <h3 id={headingId} className="font-semibold">
        Days counted
      </h3>
      <output className="block">
        <Duration days={preview.total} /> requested
      </output>
      {preview.lowestProjectedBalance !== null && (
        <p className="text-sm text-muted-foreground">
          Lowest projected balance <Duration days={preview.lowestProjectedBalance} />
        </p>
      )}
      <ul className="grid max-h-60 gap-2 overflow-y-auto">
        {preview.days.map((day) => {
          const selectId = `${fieldPrefix}-${day.date}`;
          return (
            <li
              key={day.date}
              className="flex flex-wrap items-center justify-between gap-2 text-sm"
            >
              <label htmlFor={selectId}>
                <DateText value={day.date} />
              </label>
              <OptionSelect
                id={selectId}
                inline
                options={halves}
                value={values.find((value) => value.date === day.date)?.half ?? "full"}
                onValueChange={(next) => {
                  const half = Object.values(DayHalf).find((value) => value === next);
                  const rest = values.filter((value) => value.date !== day.date);
                  onChange(half ? [...rest, { date: day.date, half }] : rest);
                }}
              />
            </li>
          );
        })}
        {preview.notCounted.map((day) => (
          <li key={day.date} className="text-sm text-muted-foreground">
            <DateText value={day.date} /> · Not counted ({day.holidayName ?? "weekend or day off"})
          </li>
        ))}
      </ul>
    </section>
  );
}

function rangeKey(values: Pick<LeaveRequestValues, "leavePolicyId" | "startDate" | "endDate">) {
  return [values.leavePolicyId, values.startDate, values.endDate].join("|");
}

type Review = { payload: LeaveRequestValues; data: PreviewLeaveRequestResponse };

function previewMatches(review: Review | null, data: LeaveRequestValues) {
  return (
    review !== null &&
    rangeKey(review.payload) === rangeKey(data) &&
    JSON.stringify(review.payload.portions) === JSON.stringify(data.portions)
  );
}

function RequestFields({
  form,
  policies,
  pending,
  onPreview,
}: {
  form: UseFormReturn<LeaveRequestValues>;
  policies: LeavePolicyBalance[];
  pending: boolean;
  onPreview: () => void;
}) {
  // A first date moved past the last date takes the last date with it, so a one-day request
  // needs only its first date.
  const startDate = useWatch({ control: form.control, name: "startDate" });
  useEffect(() => {
    const endDate = form.getValues("endDate");
    if (startDate && endDate && endDate < startDate) {
      form.setValue("endDate", startDate, { shouldValidate: true });
    }
  }, [form, startDate]);
  return (
    <>
      <Field
        variant="select"
        control={form.control}
        name="leavePolicyId"
        label="Leave policy"
        required
        options={policies.map(({ policy }) => ({ value: policy.id, label: policy.name }))}
      />
      <div className="grid gap-3 sm:grid-cols-2">
        <DateField control={form.control} name="startDate" label="First date" required />
        <DateField control={form.control} name="endDate" label="Last date" required />
      </div>
      <Field variant="textarea" control={form.control} name="reason" label="Reason" />
      <Button type="button" variant="outline" pending={pending} onClick={onPreview}>
        <CalendarSearchIcon aria-hidden />
        Preview dates
      </Button>
    </>
  );
}

function useLeaveRequestSheet(today: string, onClose: () => void) {
  const router = useRouter();
  const invalidate = useInvalidateLeave();
  const preview = usePreviewLeaveRequest();
  const submit = useSubmitLeaveRequest();
  const [review, setReview] = useState<Review | null>(null);
  const form = useForm<LeaveRequestValues>({
    resolver: zodResolver(leaveRequestSchema),
    defaultValues: {
      leavePolicyId: "",
      startDate: today,
      endDate: today,
      portions: [],
      reason: "",
    },
  });

  async function save(values: LeaveRequestValues, previewOnly: boolean) {
    try {
      const data = withinRange(values);
      if (previewOnly || !previewMatches(review, data)) {
        setReview({ payload: data, data: await preview.mutateAsync({ data }) });
        form.clearErrors("root.server");
        if (!previewOnly) {
          form.setError("root.server", {
            message: "Review the counted days, then submit the request.",
          });
        }
        return;
      }
      const request = await submit.mutateAsync({ data });
      await invalidate({ requestId: request.id });
      notify.success("Leave request submitted.");
      onClose();
      router.push(routes.leaveRequest(request.id));
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return { form, review, previewPending: preview.isPending, save };
}

export function LeaveRequestDialog({
  policies,
  today,
  onClose,
}: {
  policies: LeavePolicyBalance[];
  today: string;
  onClose: () => void;
}) {
  const { form, review, previewPending, save } = useLeaveRequestSheet(today, onClose);
  const [leavePolicyId, startDate, endDate, portions] = useWatch({
    control: form.control,
    name: ["leavePolicyId", "startDate", "endDate", "portions"],
  });
  const visible =
    review && rangeKey(review.payload) === rangeKey({ leavePolicyId, startDate, endDate })
      ? review
      : null;

  return (
    <FormSheet
      open
      title="Request leave"
      form={form}
      submitLabel="Submit request"
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      onSubmit={(data) => save(data, false)}
    >
      <RequestFields
        form={form}
        policies={policies}
        pending={previewPending}
        onPreview={() => void form.handleSubmit((data) => save(data, true))()}
      />
      {visible && (
        <PreviewDays
          preview={visible.data}
          values={portions}
          onChange={(parts) => {
            form.setValue("portions", parts, { shouldDirty: true });
            void save({ ...form.getValues(), portions: parts }, true);
          }}
        />
      )}
    </FormSheet>
  );
}
