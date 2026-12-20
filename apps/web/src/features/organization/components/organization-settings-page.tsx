"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Buildings2Icon } from "@solar-icons/react/linear/buildings-2";
import { GalleryIcon } from "@solar-icons/react/linear/gallery";
import { TagIcon } from "@solar-icons/react/linear/tag";
import { type Control, useForm } from "react-hook-form";
import { Combobox } from "@/components/shared/combobox";
import { ErrorState } from "@/components/shared/error-state";
import { Field, FormError } from "@/components/shared/field";
import { FormActions } from "@/components/shared/form-actions";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { CardSkeleton } from "@/components/shared/skeletons";
import { SectionCard } from "@/components/shared/section-card";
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

const zoneNames = Intl.supportedValuesOf("timeZone");

// The list leaves out aliases such as "UTC", so the organization's own zone joins it when it is
// one of those: the field always shows the zone that is saved.
function timeZoneOptions(current: string) {
  const zones = zoneNames.includes(current) ? zoneNames : [current, ...zoneNames];
  return zones.map((zone) => ({ value: zone, label: zone.replaceAll("_", " ") }));
}

const fields = "grid gap-4 md:grid-cols-2";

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
      applyProblemDetails(form, error, { "organization.currency_in_use": "currency" });
    }
  }

  const nextNumber = `${settings.employeeNumberPrefix}${String(settings.nextEmployeeNumber).padStart(4, "0")}`;

  const timeZones = timeZoneOptions(settings.timeZone);

  return (
    <form
      noValidate
      className="flex flex-col gap-4 md:gap-6"
      onSubmit={(event) => void form.handleSubmit(submit)(event)}
    >
      <SectionCard
        icon={Buildings2Icon}
        title="Organization"
        description="The name people see, and the zone and currency every record follows."
      >
        <div className={fields}>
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
        </div>
      </SectionCard>
      <SectionCard
        icon={TagIcon}
        title="Employee numbers"
        description="A new prefix applies only to numbers given out after the change."
        action={
          <span className="rounded-full bg-muted px-2.5 py-1 text-xs font-medium tabular-nums">
            Next: {nextNumber}
          </span>
        }
      >
        <div className={fields}>
          <Field
            variant="text"
            control={form.control}
            name="employeeNumberPrefix"
            label="Prefix"
            required
          />
        </div>
      </SectionCard>
      <FormError message={form.formState.errors.root?.["server"]?.message} />
      <FormActions submitLabel="Save" pending={form.formState.isSubmitting} />
    </form>
  );
}

function Logo({ settings }: { settings: OrganizationSettingsResponse }) {
  const invalidate = useInvalidateSettings();
  const replace = useReplaceOrganizationLogo({ mutation: { onSuccess: invalidate } });
  const remove = useRemoveOrganizationLogo({ mutation: { onSuccess: invalidate } });
  return (
    <SectionCard
      icon={GalleryIcon}
      title="Logo"
      description="One image for the organization."
      className="self-start"
    >
      <ImageControl
        label="Logo"
        url={settings.logoUrl}
        onUpload={(file) => replace.mutateAsync({ data: { file } })}
        onRemove={() => remove.mutateAsync()}
      />
    </SectionCard>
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
        <div className="grid gap-4 md:gap-6 lg:grid-cols-3">
          <div className="lg:col-span-2">
            <SettingsForm settings={settings.data} />
          </div>
          <Logo settings={settings.data} />
        </div>
      )}
    </Page>
  );
}
