"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Controller, type UseFormReturn, useForm } from "react-hook-form";
import { Combobox, type ComboboxOption } from "@/components/shared/combobox";
import { Field, FormError } from "@/components/shared/field";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { applyProblemDetails } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { type SetupValues, setupSchema } from "../schemas";
import { setupApi } from "../setup-api";

const fixedHint = "Fixed for the organization: it has one time zone and one currency.";

function browserTimeZone(): string {
  return Intl.DateTimeFormat().resolvedOptions().timeZone;
}

const timeZones = Intl.supportedValuesOf("timeZone").map((zone) => ({ value: zone, label: zone }));
const currencyNames = new Intl.DisplayNames(["en-US"], { type: "currency" });
const currencies = Intl.supportedValuesOf("currency").map((code) => ({
  value: code,
  label: `${code} · ${currencyNames.of(code) ?? code}`,
}));

// A searchable list field, fixed for the organization once chosen.
function ListField({
  form,
  name,
  label,
  options,
}: {
  form: UseFormReturn<SetupValues>;
  name: "timeZone" | "currency";
  label: string;
  options: ComboboxOption[];
}) {
  return (
    <Field label={label} required hint={fixedHint} error={form.formState.errors[name]?.message}>
      {(control) => (
        <Controller
          control={form.control}
          name={name}
          render={({ field }) => (
            <Combobox
              {...control}
              options={options}
              value={field.value}
              onChange={(value) => field.onChange(value ?? "")}
            />
          )}
        />
      )}
    </Field>
  );
}

// The first Admin: name, email and password (SEC-15).
function FirstAdminFields({ form }: { form: UseFormReturn<SetupValues> }) {
  const { errors } = form.formState;
  return (
    <>
      <Field label="Your full name" required error={errors.fullName?.message}>
        {(control) => <Input autoComplete="name" {...control} {...form.register("fullName")} />}
      </Field>
      <Field label="Your work email" required error={errors.email?.message}>
        {(control) => (
          <Input type="email" autoComplete="email" {...control} {...form.register("email")} />
        )}
      </Field>
      <Field
        label="Password"
        required
        hint="At least 10 characters."
        error={errors.password?.message}
      >
        {(control) => (
          <Input
            type="password"
            autoComplete="new-password"
            {...control}
            {...form.register("password")}
          />
        )}
      </Field>
      <Field label="Confirm password" required error={errors.confirmPassword?.message}>
        {(control) => (
          <Input
            type="password"
            autoComplete="new-password"
            {...control}
            {...form.register("confirmPassword")}
          />
        )}
      </Field>
    </>
  );
}

// Step 2 of first-run setup (08-self-hosting.md §6.2): the organization and the first Admin.
// Success signs the Admin in and opens the dashboard (HOST-57).
export function SetupOrganizationStep({ code }: { code: string }) {
  const form = useForm<SetupValues>({
    resolver: zodResolver(setupSchema),
    defaultValues: {
      organizationName: "",
      timeZone: browserTimeZone(),
      currency: "USD",
      companyName: "",
      fullName: "",
      email: "",
      password: "",
      confirmPassword: "",
    },
  });
  const { errors, isSubmitting } = form.formState;

  async function onSubmit(values: SetupValues) {
    try {
      await setupApi.complete(code, values);
      window.location.assign(routes.admin.dashboard);
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  // The first company's legal name starts as the organization's name (§6.2).
  const organizationName = form.register("organizationName", {
    onBlur: (event: { target: { value: string } }) => {
      if (form.getValues("companyName") === "") {
        form.setValue("companyName", event.target.value.trim());
      }
    },
  });

  return (
    <form
      noValidate
      className="flex flex-col gap-4"
      onSubmit={(event) => void form.handleSubmit(onSubmit)(event)}
    >
      <Field label="Organization name" required error={errors.organizationName?.message}>
        {(control) => <Input autoComplete="organization" {...control} {...organizationName} />}
      </Field>
      <ListField form={form} name="timeZone" label="Time zone" options={timeZones} />
      <ListField form={form} name="currency" label="Currency" options={currencies} />
      <Field label="First company (legal name)" required error={errors.companyName?.message}>
        {(control) => <Input {...control} {...form.register("companyName")} />}
      </Field>
      <FirstAdminFields form={form} />
      <FormError message={errors.root?.["server"]?.message} />
      <Button type="submit" pending={isSubmitting}>
        Create organization
      </Button>
    </form>
  );
}
