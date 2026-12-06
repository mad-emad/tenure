"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { Field, FormError } from "@/components/shared/field";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { applyProblemDetails } from "@/lib/api/problem";
import { type SetupCodeValues, setupCodeSchema } from "../schemas";
import { setupApi } from "../setup-api";

// Step 1 of first-run setup (08-self-hosting.md §6.2): the code from the API log.
export function SetupCodeStep({ onAccepted }: { onAccepted: (code: string) => void }) {
  const form = useForm<SetupCodeValues>({
    resolver: zodResolver(setupCodeSchema),
    defaultValues: { code: "" },
  });
  const { errors, isSubmitting } = form.formState;

  async function onSubmit(values: SetupCodeValues) {
    try {
      await setupApi.checkCode(values.code);
      onAccepted(values.code);
    } catch (error) {
      applyProblemDetails(form, error, { "setup.invalid_code": "code" });
    }
  }

  return (
    <form
      noValidate
      className="flex flex-col gap-4"
      onSubmit={(event) => void form.handleSubmit(onSubmit)(event)}
    >
      <Field
        label="Setup code"
        hint={
          <>
            Find it in the API log: <code className="font-mono">docker compose logs api</code>
          </>
        }
        error={errors.code?.message}
      >
        {(control) => (
          <Input autoComplete="off" spellCheck={false} {...control} {...form.register("code")} />
        )}
      </Field>
      <FormError message={errors.root?.["server"]?.message} />
      <Button type="submit" pending={isSubmitting}>
        Continue
      </Button>
    </form>
  );
}
