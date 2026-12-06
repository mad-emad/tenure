"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { Field, FormError } from "@/components/shared/field";
import { FormActions } from "@/components/shared/form-actions";
import { notify } from "@/components/shared/notify";
import { applyProblemDetails } from "@/lib/api/problem";
import { identityApi } from "../identity-api";
import { type ChangePasswordValues, changePasswordSchema } from "../schemas";

const empty: ChangePasswordValues = { currentPassword: "", password: "", confirmPassword: "" };

// Change one's own password (04-security.md SEC-18). Field paths follow the request
// (`newPassword` maps to the form's `password`).
export function ChangePasswordForm() {
  const form = useForm<ChangePasswordValues>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: empty,
  });
  const { errors, isSubmitting } = form.formState;

  async function onSubmit(values: ChangePasswordValues) {
    try {
      await identityApi.changePassword({
        currentPassword: values.currentPassword,
        newPassword: values.password,
      });
      form.reset(empty);
      notify.success("Password changed.");
    } catch (error) {
      applyProblemDetails(form, error, { "identity.invalid_credentials": "currentPassword" });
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
        name="password"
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
