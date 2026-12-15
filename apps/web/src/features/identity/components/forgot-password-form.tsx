"use client";

import { LetterIcon } from "@solar-icons/react/linear/letter";
import { ArrowLeftIcon } from "@solar-icons/react/linear/arrow-left";
import { zodResolver } from "@hookform/resolvers/zod";
import Link from "next/link";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { AuthCard } from "@/components/shared/auth-card";
import { Field, FormError } from "@/components/shared/field";
import { Button } from "@/components/ui/button";
import { useRequestPasswordReset } from "@/lib/api/generated/identity/identity";
import { applyProblemDetails } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { type ForgotPasswordValues, forgotPasswordSchema } from "../schemas";

// The fixed answer of 08-self-hosting.md HOST-75: it never reveals whether the address exists or
// whether email is configured.
const resetRequestedText =
  "If an account exists for this address, a reset link has been sent. If you do not receive anything, ask an Admin for a reset link.";

export function ForgotPasswordForm() {
  const [sent, setSent] = useState(false);
  const requestReset = useRequestPasswordReset();
  const form = useForm<ForgotPasswordValues>({
    resolver: zodResolver(forgotPasswordSchema),
    defaultValues: { email: "" },
  });
  const { errors, isSubmitting } = form.formState;

  async function onSubmit(values: ForgotPasswordValues) {
    try {
      await requestReset.mutateAsync({ data: values });
      setSent(true);
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <AuthCard title="Forgot password">
      {sent ? (
        <output className="block text-center text-sm text-muted-foreground">
          {resetRequestedText}
        </output>
      ) : (
        <form
          noValidate
          className="flex flex-col gap-4"
          onSubmit={(event) => void form.handleSubmit(onSubmit)(event)}
        >
          <Field
            variant="credential"
            type="email"
            placeholder="you@example.com"
            autoComplete="email"
            control={form.control}
            name="email"
            label="Email"
          />
          <FormError message={errors.root?.["server"]?.message} />
          <Button type="submit" pending={isSubmitting}>
            <LetterIcon aria-hidden />
            Send reset link
          </Button>
        </form>
      )}
      <Button asChild variant="link" className="self-center">
        <Link href={routes.signIn}>
          <ArrowLeftIcon aria-hidden className="rtl:rotate-180" />
          Back to sign in
        </Link>
      </Button>
    </AuthCard>
  );
}
