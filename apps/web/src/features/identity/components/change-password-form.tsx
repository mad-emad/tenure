"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { Field, FormError } from "@/components/shared/field";
import { FormActions } from "@/components/shared/form-actions";
import { notify } from "@/components/shared/notify";
import { useChangeOwnPassword } from "@/lib/api/generated/identity/identity";
import { applyProblemDetails } from "@/lib/api/problem";
import { type ChangePasswordValues, changePasswordSchema } from "../schemas";

const empty: ChangePasswordValues = { currentPassword: "", newPassword: "", confirmPassword: "" };

// Change one's own password (04-security.md SEC-18). The form's field names are the request's,
// so a wrong current password (a field error on `currentPassword`) shows under its field. No query
// shows anything the change affects, so nothing is invalidated.
export function ChangePasswordForm() {
  const changePassword = useChangeOwnPassword();
  const form = useForm<ChangePasswordValues>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: empty,
  });
  const { errors, isSubmitting } = form.formState;

  async function onSubmit(values: ChangePasswordValues) {
    try {
      await changePassword.mutateAsync({
        data: { currentPassword: values.currentPassword, newPassword: values.newPassword },
      });
      form.reset(empty);
      notify.success("Password changed.");
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <form
      noValidate
      className="flex max-w-md flex-col gap-4"
      onSubmit={(event) => void form.handleSubmit(onSubmit)(event)}
    >
      <Field
        variant="text"
        type="password"
        autoComplete="current-password"
        control={form.control}
        name="currentPassword"
        label="Current password"
        required
      />
      <Field
        variant="text"
        type="password"
        autoComplete="new-password"
        control={form.control}
        name="newPassword"
        label="New password"
        required
        hint="At least 10 characters."
      />
      <Field
        variant="text"
        type="password"
        autoComplete="new-password"
        control={form.control}
        name="confirmPassword"
        label="Confirm password"
        required
      />
      <FormError message={errors.root?.["server"]?.message} />
      <FormActions submitLabel="Change password" pending={isSubmitting} />
    </form>
  );
}
