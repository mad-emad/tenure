"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import type { z } from "zod";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { useRejectAttendanceCorrection } from "@/lib/api/generated/attendance/attendance";
import { applyProblemDetails, refreshOnStateChanged } from "@/lib/api/problem";
import { useInvalidateCorrections } from "../hooks/use-invalidate-attendance";
import { type RejectFormValues, rejectSchema } from "../schemas";

// A rejection always says why (ATT-54); the note reaches the person in the decision notice.
export function RejectCorrectionDialog({ id, onClose }: { id: string; onClose: () => void }) {
  const invalidate = useInvalidateCorrections();
  const reject = useRejectAttendanceCorrection({ mutation: { onSuccess: invalidate } });
  const form = useForm<RejectFormValues, unknown, z.output<typeof rejectSchema>>({
    resolver: zodResolver(rejectSchema),
    defaultValues: { note: "" },
  });

  async function submit(values: z.output<typeof rejectSchema>) {
    try {
      await reject.mutateAsync({ id, data: values });
      notify.success("Correction rejected.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
      refreshOnStateChanged(error, invalidate);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title="Reject correction"
      form={form}
      onSubmit={submit}
      submitLabel="Reject"
    >
      <Field variant="textarea" control={form.control} name="note" label="Why" required />
    </FormDialog>
  );
}
