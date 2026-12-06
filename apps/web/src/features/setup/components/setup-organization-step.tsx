"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { type Control, useForm } from "react-hook-form";
import { Combobox } from "@/components/shared/combobox";
import { Field, FormError } from "@/components/shared/field";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { completeSetup } from "@/lib/api/generated/setup/setup";
import { applyProblemDetails } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { type SetupValues, setupSchema } from "../schemas";

const fixedHint = "Fixed for the organization: it has one time zone and one currency.";

const timeZones = Intl.supportedValuesOf("timeZone").map((zone) => ({ value: zone, label: zone }));

// The time zone, a searchable list, and the currency; both are fixed for the organization once
// chosen (§6.2).
function ZoneAndCurrencyFields({ control }: { control: Control<SetupValues> }) {
  return (
    <>
      <Field
        variant="custom"
        control={control}
        name="timeZone"
        label="Time zone"
        required
        hint={fixedHint}
        render={(field, fieldControl) => (
          <Combobox
            {...fieldControl}
            options={timeZones}
            value={field.value}
            onChange={(value) => field.onChange(value ?? "")}
          />
        )}
      />
      {/* PLACEHOLDER (WP-02 report, integrator request 8; WP-01 gap 16): a list of the server's
          currencies replaces this text field once the API exposes it. The server checks the
          code against its own list, so the web app keeps no copy of it. */}
      <Field
        variant="text"
        autoComplete="off"
        control={control}
        name="currency"
        label="Currency code"
        required
        hint={`Three letters, for example USD. ${fixedHint}`}
      />
    </>
  );
}

// The first Admin: name, email and password (04-security.md SEC-15).
function FirstAdminFields({ control }: { control: Control<SetupValues> }) {
  return (
    <>
      <Field
        variant="text"
        autoComplete="name"
        control={control}
        name="adminName"
        label="Your full name"
        required
      />
      <Field
        variant="text"
        type="email"
        autoComplete="email"
        control={control}
        name="adminEmail"
        label="Your work email"
        required
      />
      <Field
        variant="text"
        type="password"
        autoComplete="new-password"
        control={control}
        name="password"
        label="Password"
        required
        hint="At least 10 characters."
      />
      <Field
        variant="text"
        type="password"
        autoComplete="new-password"
        control={control}
        name="confirmPassword"
        label="Confirm password"
        required
      />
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
      timeZone: new Intl.DateTimeFormat().resolvedOptions().timeZone,
      currency: "USD",
      companyLegalName: "",
      adminName: "",
      adminEmail: "",
      password: "",
      confirmPassword: "",
    },
  });
  const { errors, isSubmitting } = form.formState;

  async function onSubmit(values: SetupValues) {
    try {
      await completeSetup({ code, ...values });
      window.location.assign(routes.admin.dashboard);
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <form
      noValidate
      className="flex flex-col gap-4"
      onSubmit={(event) => void form.handleSubmit(onSubmit)(event)}
    >
      <Field
        variant="custom"
        control={form.control}
        name="organizationName"
        label="Organization name"
        required
        render={(field, control) => (
          <Input
            {...control}
            autoComplete="organization"
            name={field.name}
            ref={field.ref}
            value={field.value}
            onChange={field.onChange}
            onBlur={() => {
              // The first company's legal name starts as the organization's name (§6.2).
              if (form.getValues("companyLegalName") === "") {
                form.setValue("companyLegalName", field.value.trim());
              }
              field.onBlur();
            }}
          />
        )}
      />
      <ZoneAndCurrencyFields control={form.control} />
      <Field
        variant="text"
        control={form.control}
        name="companyLegalName"
        label="First company (legal name)"
        required
      />
      <FirstAdminFields control={form.control} />
      <FormError message={errors.root?.["server"]?.message} />
      <Button type="submit" pending={isSubmitting}>
        Create organization
      </Button>
    </form>
  );
}
