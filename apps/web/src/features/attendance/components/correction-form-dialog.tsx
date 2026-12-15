"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import type { z } from "zod";
import { DateField } from "@/components/shared/date-fields";
import { TimeField } from "@/components/shared/time-field";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { useFileAttendanceCorrection } from "@/lib/api/generated/attendance/attendance";
import type { DayResponse } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { shortTime } from "../attendance-display";
import { useInvalidateCorrections } from "../hooks/use-invalidate-attendance";
import { type CorrectionFormValues, correctionSchema } from "../schemas";

type CorrectionFormDialogProps = {
  /** The day the person asks to correct, or null to choose the date in the form. */
  day: DayResponse | null;
  /** The default date when no day is given: today's work date. */
  today: string;
  onClose: () => void;
};

// Defaults from what the day already holds, so a forgotten check-out needs one field (ATT-50).
function defaults(day: DayResponse | null, today: string): CorrectionFormValues {
  const date = day?.date ?? today;
  const checkIn = day?.punches.find((p) => p.kind === "checkIn");
  const checkOut = day?.punches.findLast((p) => p.kind === "checkOut");
  return {
    date,
    checkInDate: checkIn?.localDate ?? date,
    checkInTime: checkIn === undefined ? "" : shortTime(checkIn.localTime),
    checkOutDate: checkOut?.localDate ?? date,
    checkOutTime: checkOut === undefined ? "" : shortTime(checkOut.localTime),
    reason: "",
  };
}

// A request to correct one work date's check-in and check-out (ATT-50); the person's manager or an
// Admin decides it (ATT-52). The record opens once it is filed.
export function CorrectionFormDialog({ day, today, onClose }: CorrectionFormDialogProps) {
  const router = useRouter();
  const invalidate = useInvalidateCorrections();
  const file = useFileAttendanceCorrection({ mutation: { onSuccess: invalidate } });
  const form = useForm<CorrectionFormValues, unknown, z.output<typeof correctionSchema>>({
    resolver: zodResolver(correctionSchema),
    defaultValues: defaults(day, today),
  });

  async function submit(values: z.output<typeof correctionSchema>) {
    try {
      const correction = await file.mutateAsync({ data: values });
      notify.success("Correction requested.");
      onClose();
      router.push(routes.attendanceCorrection(correction.id));
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title="Request a correction"
      description="Give the check-in and check-out you should have recorded. Overnight check-outs fall on the next date."
      form={form}
      onSubmit={submit}
      submitLabel="Request correction"
    >
      <DateField control={form.control} name="date" label="Work date" max={today} required />
      <div className="grid gap-4 sm:grid-cols-2">
        <DateField control={form.control} name="checkInDate" label="Check-in date" required />
        <TimeField control={form.control} name="checkInTime" label="Check-in time" required />
        <DateField control={form.control} name="checkOutDate" label="Check-out date" required />
        <TimeField control={form.control} name="checkOutTime" label="Check-out time" required />
      </div>
      <Field variant="textarea" control={form.control} name="reason" label="Reason" required />
    </FormDialog>
  );
}
