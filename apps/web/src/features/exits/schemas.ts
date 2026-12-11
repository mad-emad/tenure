import { z } from "zod";
import type { UpdateExitRequest } from "@/lib/api/generated/model";
export const exitSchema = z.object({
  lastWorkingDate: z.iso.date({ error: "Choose the last working day." }),
  reason: z.string().trim().min(1, "Enter a reason.").max(2000, "Use at most 2,000 characters."),
  discussedWithEmployee: z.boolean().nullable(),
  employeeId: z.string(),
}) satisfies z.ZodType<UpdateExitRequest>;
export function decisionSchema(approve: boolean) {
  return z.object({
    note: z
      .string()
      .trim()
      .min(approve ? 0 : 1, "Enter a reason.")
      .max(2000, "Use at most 2,000 characters."),
  });
}
