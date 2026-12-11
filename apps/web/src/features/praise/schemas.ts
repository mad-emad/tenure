import { z } from "zod";
import { type GivePraiseRequest, PraiseBadge } from "@/lib/api/generated/model";

export const givePraiseSchema = z.object({
  recipientId: z
    .string()
    .nullable()
    .refine((value): value is string => value !== null && value.length > 0, "Choose a colleague."),
  badge: z
    .enum(PraiseBadge)
    .nullable()
    .refine((value): value is PraiseBadge => value !== null, "Choose a badge."),
  message: z
    .string()
    .trim()
    .min(1, "Write a short message.")
    .max(500, "Keep the message to 500 characters."),
}) satisfies z.ZodType<GivePraiseRequest>;

export type GivePraiseFormValues = z.input<typeof givePraiseSchema>;
export type GivePraiseFormPayload = z.output<typeof givePraiseSchema>;
