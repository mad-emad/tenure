"use client";

import { Login2Icon } from "@solar-icons/react/linear/login-2";
import { zodResolver } from "@hookform/resolvers/zod";
import Link from "next/link";
import { useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { AuthCard } from "@/components/shared/auth-card";
import { Field, FormError } from "@/components/shared/field";
import { Button } from "@/components/ui/button";
import { getGetSessionQueryOptions, useSignIn } from "@/lib/api/generated/identity/identity";
import { applyProblemDetails } from "@/lib/api/problem";
import { homeFor, routes, safeNext } from "@/lib/routes";
import { type SignInValues, signInSchema } from "../schemas";

// Sign in with email and password (04-security.md SEC-02, 05-architecture.md WEB-05). After the
// cookie is set the session is read and the person goes to `next` or to their home, with a full
// navigation that starts a fresh cache (WEB-23), so nothing is invalidated.
export function SignInForm({ next }: { next: string | null }) {
  const queryClient = useQueryClient();
  const signIn = useSignIn();
  const form = useForm<SignInValues>({
    resolver: zodResolver(signInSchema),
    defaultValues: { email: "", password: "" },
  });
  const { errors, isSubmitting } = form.formState;

  async function onSubmit(values: SignInValues) {
    try {
      await signIn.mutateAsync({ data: values });
      const session = await queryClient.fetchQuery(getGetSessionQueryOptions());
      // A full navigation, so the server layouts read the new cookie.
      window.location.assign(safeNext(next) ?? homeFor(session));
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <AuthCard title="Sign in">
      <form
        noValidate
        className="flex flex-col gap-4"
        onSubmit={(event) => void form.handleSubmit(onSubmit)(event)}
      >
        <Field
          variant="credential"
          type="email"
          placeholder="you@example.com"
          autoComplete="username"
          control={form.control}
          name="email"
          label="Email"
        />
        <Field
          variant="credential"
          type="password"
          autoComplete="current-password"
          control={form.control}
          name="password"
          label="Password"
        />
        <FormError message={errors.root?.["server"]?.message} />
        <Button type="submit" pending={isSubmitting}>
          <Login2Icon aria-hidden />
          Sign in
        </Button>
        <Button asChild variant="link" className="self-center">
          <Link href={routes.forgotPassword}>Forgot password?</Link>
        </Button>
      </form>
    </AuthCard>
  );
}
