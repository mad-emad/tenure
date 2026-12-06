import { z } from "zod";

// The password rule of 04-security.md SEC-15: 10 to 128 characters, no composition rules. The
// "not equal to the email" rule is the API's; its field error is mapped onto the field.
const password = z
  .string()
  .min(10, "Use at least 10 characters.")
  .max(128, "Use at most 128 characters.");

const email = z
  .string()
  .trim()
  .min(1, "Enter your email address.")
  .max(254, "Use at most 254 characters.")
  .pipe(z.email("Enter a valid email address."));

export const signInSchema = z.object({
  email,
  password: z.string().min(1, "Enter your password.").max(128, "Use at most 128 characters."),
});

export const forgotPasswordSchema = z.object({ email });

const matching = (value: { password: string; confirmPassword: string }) =>
  value.password === value.confirmPassword;
const mismatch = { message: "The passwords do not match.", path: ["confirmPassword"] };

/** Choosing a password from a reset or invitation link. */
export const newPasswordSchema = z
  .object({ password, confirmPassword: z.string() })
  .refine(matching, mismatch);

export const changePasswordSchema = z
  .object({
    currentPassword: z
      .string()
      .min(1, "Enter your current password.")
      .max(128, "Use at most 128 characters."),
    newPassword: password,
    confirmPassword: z.string(),
  })
  .refine((value) => value.newPassword === value.confirmPassword, mismatch);

export type SignInValues = z.infer<typeof signInSchema>;
export type ForgotPasswordValues = z.infer<typeof forgotPasswordSchema>;
export type NewPasswordValues = z.infer<typeof newPasswordSchema>;
export type ChangePasswordValues = z.infer<typeof changePasswordSchema>;
