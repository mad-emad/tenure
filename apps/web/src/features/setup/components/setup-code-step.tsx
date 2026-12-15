"use client";

import { ArrowRightIcon } from "@solar-icons/react/linear/arrow-right";
import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { Field, FormError } from "@/components/shared/field";
import { Button } from "@/components/ui/button";
import { useCheckSetupCode } from "@/lib/api/generated/setup/setup";
import { applyProblemDetails } from "@/lib/api/problem";
import { type SetupCodeValues, setupCodeSchema } from "../schemas";

// Step 1 of first-run setup (08-self-hosting.md §6.2): the code from the API log.
export function SetupCodeStep({ onAccepted }: { onAccepted: (code: string) => void }) {
  const checkCode = useCheckSetupCode();
  const form = useForm<SetupCodeValues>({
    resolver: zodResolver(setupCodeSchema),
    defaultValues: { code: "" },
  });
  const { errors, isSubmitting } = form.formState;

  async function onSubmit(values: SetupCodeValues) {
    try {
      await checkCode.mutateAsync({ data: { code: values.code } });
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
        variant="text"
        autoComplete="off"
        control={form.control}
        name="code"
        label="Setup code"
        hint={
          <>
            Find it in the API log: <code className="font-mono">docker compose logs api</code>
          </>
        }
      />
      <FormError message={errors.root?.["server"]?.message} />
      <Button type="submit" pending={isSubmitting}>
        <ArrowRightIcon aria-hidden className="rtl:rotate-180" />
        Continue
      </Button>
    </form>
  );
}
