"use client";

import type { UseFormRegisterReturn } from "react-hook-form";
import { Field } from "@/components/shared/field";
import { Input } from "@/components/ui/input";

// The new password and its confirmation, shared by reset, activation and settings.
export function PasswordFields({
  newField,
  confirmField,
  errors,
  label = "New password",
}: {
  newField: UseFormRegisterReturn;
  confirmField: UseFormRegisterReturn;
  errors: { password?: { message?: string }; confirmPassword?: { message?: string } };
  label?: string;
}) {
  return (
    <>
      <Field label={label} required hint="At least 10 characters." error={errors.password?.message}>
        {(control) => (
          <Input type="password" autoComplete="new-password" {...control} {...newField} />
        )}
      </Field>
      <Field label="Confirm password" required error={errors.confirmPassword?.message}>
        {(control) => (
          <Input type="password" autoComplete="new-password" {...control} {...confirmField} />
        )}
      </Field>
    </>
  );
}
