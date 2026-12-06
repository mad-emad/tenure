"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { type Control, useForm } from "react-hook-form";
import { Combobox, type ComboboxOption } from "@/components/shared/combobox";
import { Field, FormError } from "@/components/shared/field";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { applyProblemDetails } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { type SetupValues, setupSchema } from "../schemas";
import { setupApi } from "../setup-api";

const fixedHint = "Fixed for the organization: it has one time zone and one currency.";

const timeZones = Intl.supportedValuesOf("timeZone").map((zone) => ({ value: zone, label: zone }));
const currencyNames = new Intl.DisplayNames(["en-US"], { type: "currency" });
const currencies = Intl.supportedValuesOf("currency").map((code) => ({
  value: code,
  label: `${code} · ${currencyNames.of(code) ?? code}`,
}));

// A searchable list, fixed for the organization once chosen (§6.2).
function ListField(props: {
  control: Control<SetupValues>;
  name: "timeZone" | "currency";
  label: string;
  options: ComboboxOption[];
}) {
  return (
    <Field
      variant="custom"
      control={props.control}
      name={props.name}
      label={props.label}
      required
      hint={fixedHint}
      render={(field, control) => (
        <Combobox
          {...control}
          options={props.options}
          value={field.value}
          onChange={(value) => field.onChange(value ?? "")}
        />
      )}
    />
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
        name="fullName"
        label="Your full name"
        required
      />
      <Field
        variant="text"
        type="email"
        autoComplete="email"
        control={control}
        name="email"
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
              if (form.getValues("companyName") === "") {
                form.setValue("companyName", field.value.trim());
              }
              field.onBlur();
            }}
          />
        )}
      />
      <ListField control={form.control} name="timeZone" label="Time zone" options={timeZones} />
      <ListField control={form.control} name="currency" label="Currency" options={currencies} />
      <Field
        variant="text"
        control={form.control}
        name="companyName"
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
