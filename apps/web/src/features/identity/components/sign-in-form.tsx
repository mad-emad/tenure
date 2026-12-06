"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import Link from "next/link";
import { useForm } from "react-hook-form";
import { AuthCard } from "@/components/shared/auth-card";
import { Field, FormError } from "@/components/shared/field";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { applyProblemDetails } from "@/lib/api/problem";
import { homeFor, routes, safeNext } from "@/lib/routes";
import { identityApi } from "../identity-api";
import { type SignInValues, signInSchema } from "../schemas";

// Sign in with email and password (04-security.md SEC-02, 05-architecture.md WEB-05). After the
// cookie is set the session is read and the person goes to `next` or to their home.
export function SignInForm({ next }: { next: string | null }) {
  const form = useForm<SignInValues>({
    resolver: zodResolver(signInSchema),
    defaultValues: { email: "", password: "" },
  });
  const { errors, isSubmitting } = form.formState;

  async function onSubmit(values: SignInValues) {
    try {
      await identityApi.signIn(values);
      const session = await identityApi.readSession();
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
        <Field label="Email" error={errors.email?.message}>
          {(control) => (
            <Input type="email" autoComplete="username" {...control} {...form.register("email")} />
          )}
        </Field>
        <Field label="Password" error={errors.password?.message}>
          {(control) => (
            <Input
              type="password"
              autoComplete="current-password"
              {...control}
              {...form.register("password")}
            />
          )}
        </Field>
        <FormError message={errors.root?.["server"]?.message} />
        <Button type="submit" pending={isSubmitting}>
          Sign in
        </Button>
        <Button asChild variant="link" className="self-center">
          <Link href={routes.forgotPassword}>Forgot password?</Link>
        </Button>
      </form>
    </AuthCard>
  );
}
