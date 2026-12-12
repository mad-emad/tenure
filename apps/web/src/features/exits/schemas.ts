import { z } from "zod";
import type { UpdateExitRequest } from "@/lib/api/generated/model";
export const exitSchema = z.object({
  lastWorkingDate: z.iso.date({ error: "Choose the last working day." }),
  reason: z.string().trim().min(1, "Enter a reason.").max(2000, "Use at most 2,000 characters."),
  // A radio group holds strings; "not chosen yet" is null, refused for a termination on submit.
  discussedWithEmployee: z.enum(["yes", "no"]).nullable(),
  employeeId: z.string(),
});
/** The request a form's values send; a resignation carries no "discussed" answer (EXIT-02). */
export function toExitRequest(
  { lastWorkingDate, reason, discussedWithEmployee }: z.output<typeof exitSchema>,
  termination: boolean,
): Required<UpdateExitRequest> {
  return {
    lastWorkingDate,
    reason,
    discussedWithEmployee:
      termination && discussedWithEmployee !== null ? discussedWithEmployee === "yes" : null,
  };
}
export function decisionSchema(approve: boolean) {
  return z.object({
    note: z
      .string()
      .trim()
      .min(approve ? 0 : 1, "Enter a reason.")
      .max(2000, "Use at most 2,000 characters."),
  });
}
