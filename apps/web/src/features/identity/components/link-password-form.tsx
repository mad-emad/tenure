"use client";

import { KeyIcon } from "@solar-icons/react/linear/key";
import { ArrowLeftIcon } from "@solar-icons/react/linear/arrow-left";
import { zodResolver } from "@hookform/resolvers/zod";
import type { Route } from "next";
import Link from "next/link";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Field, FormError } from "@/components/shared/field";
import { notify } from "@/components/shared/notify";
import { Button } from "@/components/ui/button";
import { ApiError, applyProblemDetails } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { type NewPasswordValues, newPasswordSchema } from "../schemas";
import { DemoPasswordNotice } from "./demo-password-notice";

const linkInvalidText = "This link is no longer valid. Ask your administrator for a new one.";

/** True for the refusal that a demo organization's link gets (04-security.md SEC-40). */
export function isDemoRefusal(error: unknown): boolean {
  return (
    error instanceof ApiError && error.status === 403 && error.code === "demo.feature_disabled"
  );
}

// The password form of a reset or invitation link (04-security.md SEC-24). A demo refusal
// replaces the form with the demo explanation (05-architecture.md WEB-07); success sends the
// person to sign in.
export function LinkPasswordForm({
  submit,
  submitLabel,
  demoBackHref,
}: {
  submit: (password: string) => Promise<unknown>;
  submitLabel: string;
  demoBackHref: Route;
}) {
  const [demoRefused, setDemoRefused] = useState(false);
  const form = useForm<NewPasswordValues>({
    resolver: zodResolver(newPasswordSchema),
    defaultValues: { password: "", confirmPassword: "" },
  });
  const { errors, isSubmitting } = form.formState;

  async function onSubmit(values: NewPasswordValues) {
    try {
      await submit(values.password);
      notify.success("Your password is set.", "Sign in with your new password.");
      window.location.assign(routes.signIn);
    } catch (error) {
      if (isDemoRefusal(error)) {
        setDemoRefused(true);
        return;
      }
      applyProblemDetails(form, error);
    }
  }

  if (demoRefused) {
    return <DemoPasswordNotice backHref={demoBackHref} />;
  }
  return (
    <form
      noValidate
      className="flex flex-col gap-4"
      onSubmit={(event) => void form.handleSubmit(onSubmit)(event)}
    >
      <Field
        variant="credential"
        type="password"
        autoComplete="new-password"
        control={form.control}
        name="password"
        label="New password"
        required
        hint="At least 10 characters."
      />
      <Field
        variant="credential"
        type="password"
        autoComplete="new-password"
        control={form.control}
        name="confirmPassword"
        label="Confirm password"
        required
      />
      <FormError message={errors.root?.["server"]?.message} />
      <Button type="submit" pending={isSubmitting}>
        <KeyIcon aria-hidden />
        {submitLabel}
      </Button>
    </form>
  );
}

/** What a link without a usable token shows. */
export function LinkInvalid() {
  return (
    <div className="flex flex-col gap-4 text-center">
      <p className="text-sm text-muted-foreground">{linkInvalidText}</p>
      <Button asChild variant="outline">
        <Link href={routes.signIn}>
          <ArrowLeftIcon aria-hidden className="rtl:rotate-180" />
          Back to sign in
        </Link>
      </Button>
    </div>
  );
}
