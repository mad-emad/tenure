"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { Field, FormError } from "@/components/shared/field";
import { FormActions } from "@/components/shared/form-actions";
import { notify } from "@/components/shared/notify";
import { Input } from "@/components/ui/input";
import { applyProblemDetails } from "@/lib/api/problem";
import { identityApi } from "../identity-api";
import { type ChangePasswordValues, changePasswordSchema } from "../schemas";
import { PasswordFields } from "./password-fields";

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
      <Field label="Current password" required error={errors.currentPassword?.message}>
        {(control) => (
          <Input
            type="password"
            autoComplete="current-password"
            {...control}
            {...form.register("currentPassword")}
          />
        )}
      </Field>
      <PasswordFields
        newField={form.register("password")}
        confirmField={form.register("confirmPassword")}
        errors={errors}
      />
      <FormError message={errors.root?.["server"]?.message} />
      <FormActions submitLabel="Change password" pending={isSubmitting} />
    </form>
  );
}
