import { z } from "zod";

// The setup form of 08-self-hosting.md §6.2; the password rule is 04-security.md SEC-15. Field
// names are the request's (`CompleteSetupRequest`), so server field errors land on their fields.
const text = (min: number, max: number, empty: string) =>
  z
    .string()
    .trim()
    .min(1, empty)
    .min(min, `Use at least ${String(min)} characters.`)
    .max(max, `Use at most ${String(max)} characters.`);

export const setupCodeSchema = z.object({
  code: z.string().trim().min(1, "Enter the setup code."),
});

export const setupSchema = z
  .object({
    organizationName: text(2, 100, "Enter the organization's name."),
    timeZone: z.string().min(1, "Choose a time zone."),
    currency: z
      .string()
      .trim()
      .toUpperCase()
      .regex(/^[A-Z]{3}$/, "Enter a three-letter currency code, for example USD."),
    companyLegalName: text(2, 150, "Enter the company's legal name."),
    adminName: text(1, 100, "Enter your full name."),
    adminEmail: z
      .string()
      .trim()
      .min(1, "Enter your work email.")
      .max(254, "Use at most 254 characters.")
      .pipe(z.email("Enter a valid email address.")),
    password: z
      .string()
      .min(10, "Use at least 10 characters.")
      .max(128, "Use at most 128 characters."),
    confirmPassword: z.string(),
  })
  .refine((value) => value.password === value.confirmPassword, {
    message: "The passwords do not match.",
    path: ["confirmPassword"],
  });

export type SetupCodeValues = z.infer<typeof setupCodeSchema>;
export type SetupValues = z.infer<typeof setupSchema>;
