"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { type Control, useForm } from "react-hook-form";
import { Combobox } from "@/components/shared/combobox";
import { ErrorState } from "@/components/shared/error-state";
import { Field, FormSection } from "@/components/shared/field";
import { FormActions } from "@/components/shared/form-actions";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { CardSkeleton } from "@/components/shared/skeletons";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import type { OrganizationSettingsResponse } from "@/lib/api/generated/model";
import {
  useGetOrganizationSettings,
  useRemoveOrganizationLogo,
  useReplaceOrganizationLogo,
  useUpdateOrganizationSettings,
} from "@/lib/api/generated/organization/organization";
import { applyProblemDetails } from "@/lib/api/problem";
import { formatCurrencyName } from "@/lib/format";
import { useInvalidateSettings } from "../hooks/use-invalidate-settings";
import {
  currencyCodes,
  type SettingsFormValues,
  type SettingsRequest,
  settingsSchema,
} from "../schemas";
import { ImageControl } from "./image-control";

const timeZones = Intl.supportedValuesOf("timeZone").map((zone) => ({ value: zone, label: zone }));
const currencies = currencyCodes.map((code) => ({
  value: code,
  label: `${formatCurrencyName(code)} (${code})`,
}));

// ORG-04: the currency changes only while the organization holds no amount.
function CurrencyField({
  control,
  canChange,
}: {
  control: Control<SettingsFormValues, unknown, SettingsRequest>;
  canChange: boolean;
}) {
  return (
    <Field
      variant="custom"
      control={control}
      name="currency"
      label="Currency"
      required
      disabled={!canChange}
      hint={
        canChange
          ? "Every amount is in this currency."
          : "Amounts are already recorded, so the currency can no longer change."
      }
      render={(field, fieldControl) => (
        <Combobox
          {...fieldControl}
          disabled={!canChange}
          options={currencies}
          value={field.value}
          onChange={(value) => field.onChange(value ?? "")}
        />
      )}
    />
  );
}

function SettingsForm({ settings }: { settings: OrganizationSettingsResponse }) {
  const invalidate = useInvalidateSettings();
  const update = useUpdateOrganizationSettings({ mutation: { onSuccess: invalidate } });
  const form = useForm<SettingsFormValues, unknown, SettingsRequest>({
    resolver: zodResolver(settingsSchema),
    defaultValues: {
      name: settings.name,
      timeZone: settings.timeZone,
      currency: currencyCodes.find((code) => code === settings.currency) ?? "USD",
      employeeNumberPrefix: settings.employeeNumberPrefix,
    },
  });

  async function submit(values: SettingsRequest) {
    try {
      const saved = await update.mutateAsync({ data: values });
      form.reset({ ...values, employeeNumberPrefix: saved.employeeNumberPrefix });
      notify.success("Settings saved.");
    } catch (error) {
      // organization.currency_in_use lands on the currency field.
      applyProblemDetails(form, error);
    }
  }

  const nextNumber = `${settings.employeeNumberPrefix}${String(settings.nextEmployeeNumber).padStart(4, "0")}`;

  return (
    <form
      noValidate
      className="flex flex-col gap-6"
      onSubmit={(event) => void form.handleSubmit(submit)(event)}
    >
      <FormSection title="Organization">
        <Field variant="text" control={form.control} name="name" label="Name" required />
        <Field
          variant="custom"
          control={form.control}
          name="timeZone"
          label="Time zone"
          required
          hint="Dates and the working day follow it."
          render={(field, control) => (
            <Combobox
              {...control}
              options={timeZones}
              value={field.value}
              onChange={(value) => field.onChange(value ?? "")}
            />
          )}
        />
        <CurrencyField control={form.control} canChange={settings.canChangeCurrency} />
      </FormSection>
      <FormSection
        title="Employee numbers"
        description="A new prefix applies only to numbers given out after the change."
      >
        <Field
          variant="text"
          control={form.control}
          name="employeeNumberPrefix"
          label="Prefix"
          required
          hint={`The next person gets ${nextNumber}.`}
        />
      </FormSection>
      <FormActions submitLabel="Save" pending={form.formState.isSubmitting} />
    </form>
  );
}

function Logo({ settings }: { settings: OrganizationSettingsResponse }) {
  const invalidate = useInvalidateSettings();
  const replace = useReplaceOrganizationLogo({ mutation: { onSuccess: invalidate } });
  const remove = useRemoveOrganizationLogo({ mutation: { onSuccess: invalidate } });
  return (
    <Card className="self-start">
      <CardHeader>
        <CardTitle>Logo</CardTitle>
      </CardHeader>
      <CardContent>
        <ImageControl
          label="Logo"
          url={settings.logoUrl}
          onUpload={(file) => replace.mutateAsync({ data: { file } })}
          onRemove={() => remove.mutateAsync()}
        />
      </CardContent>
    </Card>
  );
}

// The organization's name, time zone, currency, employee-number prefix and logo (ORG-02 to
// ORG-07). The page is in the Organization area, so every person who opens it is an Admin.
export function OrganizationSettingsPage() {
  const settings = useGetOrganizationSettings();
  return (
    <Page>
      <PageHeader title="Organization settings" />
      {settings.isPending ? (
        <CardSkeleton />
      ) : settings.isError ? (
        <ErrorState variant="page" error={settings.error} onRetry={() => void settings.refetch()} />
      ) : (
        <div className="grid gap-6 lg:grid-cols-3">
          <div className="lg:col-span-2">
            <SettingsForm settings={settings.data} />
          </div>
          <Logo settings={settings.data} />
        </div>
      )}
    </Page>
  );
}
