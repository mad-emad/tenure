import { z } from "zod";
import { AudienceScope, type AnnouncementRequest } from "@/lib/api/generated/model";
export const announcementSchema = z
  .object({
    title: z.string().trim().min(1, "Enter a title.").max(200, "Use at most 200 characters."),
    body: z
      .string()
      .trim()
      .min(1, "Write an announcement.")
      .max(5000, "Use at most 5,000 characters."),
    audienceScope: z.enum(AudienceScope),
    audienceIds: z.array(z.string().min(1)),
  })
  .refine(
    (input) =>
      input.audienceScope === AudienceScope.everyone
        ? input.audienceIds.length === 0
        : input.audienceIds.length > 0,
    { path: ["audienceIds"], message: "Choose who should see this announcement." },
  ) satisfies z.ZodType<AnnouncementRequest>;
export type AnnouncementValues = z.infer<typeof announcementSchema>;
export function mentionNames(mentions: { id: string; name: string }[]): Record<string, string> {
  return Object.fromEntries(mentions.map((person) => [person.id, person.name]));
}
