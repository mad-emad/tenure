"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useRouter } from "next/navigation";
import { type UseFormReturn, useForm, useWatch } from "react-hook-form";
import { DateField } from "@/components/shared/date-fields";
import { useDiscardChanges } from "@/components/shared/discard-changes";
import { ErrorState } from "@/components/shared/error-state";
import { Field, FormError, FormSection } from "@/components/shared/field";
import { FormActions } from "@/components/shared/form-actions";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { TagColorField } from "@/components/shared/tag-color-field";
import {
  useCreateLeavePolicy,
  useGetLeavePolicy,
  useUpdateLeavePolicy,
} from "@/lib/api/generated/leave/leave";
import {
  NullableOfAccrualFrequency as AccrualFrequency,
  AudienceScope,
  NullableOfGrantTiming as GrantTiming,
  LeavePolicyType,
  NullableOfResetFrequency as ResetFrequency,
  WaitingPeriodUnit,
  type PolicyResponse,
} from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useInvalidateLeave } from "../hooks/use-invalidate-leave";
import { type PolicyValues, policySchema, toPolicyRequest } from "../schemas";
import { LeavePolicyAudience } from "./leave-policy-audience";

function defaults(policy?: PolicyResponse): PolicyValues {
  if (!policy) {
    return {
      name: "",
      description: "",
      color: "blue",
      type: LeavePolicyType.paid,
      entitlementDays: null,
      accrualFrequency: AccrualFrequency.yearly,
      grantTiming: GrantTiming.startOfPeriod,
      resetFrequency: ResetFrequency.yearly,
      carryForwardDays: null,
      waitingPeriodValue: 0,
      waitingPeriodUnit: WaitingPeriodUnit.days,
      validFrom: "",
      validUntil: "",
      audienceScope: AudienceScope.everyone,
      audienceIds: [],
    };
  }

  return {
    ...policy,
    accrualFrequency: policy.accrualFrequency ?? AccrualFrequency.yearly,
    grantTiming: policy.grantTiming ?? GrantTiming.startOfPeriod,
    resetFrequency: policy.resetFrequency ?? ResetFrequency.yearly,
    validUntil: policy.validUntil ?? "",
    audienceIds: policy.audience.map((entry) => entry.id),
  };
}

const types = [
  { value: LeavePolicyType.paid, label: "Paid" },
  { value: LeavePolicyType.unpaid, label: "Unpaid" },
];
const accruals = [
  { value: AccrualFrequency.yearly, label: "Yearly" },
  { value: AccrualFrequency.monthly, label: "Monthly" },
];
const timing = [
  { value: GrantTiming.startOfPeriod, label: "Start of period" },
  { value: GrantTiming.endOfPeriod, label: "End of period" },
];
const resets = [
  { value: ResetFrequency.yearly, label: "Yearly" },
  { value: ResetFrequency.never, label: "Never" },
];
const periods = [
  { value: WaitingPeriodUnit.days, label: "Days" },
  { value: WaitingPeriodUnit.months, label: "Months" },
  { value: WaitingPeriodUnit.years, label: "Years" },
];

function PolicyDetails({ form, locked }: { form: UseFormReturn<PolicyValues>; locked: boolean }) {
  return (
    <FormSection title="Policy details">
      <Field variant="text" control={form.control} name="name" label="Name" required />
      <Field
        variant="custom"
        control={form.control}
        name="color"
        label="Colour"
        render={(field, control) => (
          <TagColorField {...control} value={field.value} onChange={field.onChange} />
        )}
      />
      <Field variant="textarea" control={form.control} name="description" label="Description" />
      <Field
        variant="select"
        control={form.control}
        name="type"
        label="Type"
        options={types}
        disabled={locked}
        hint={locked ? "A policy with requests or adjustments keeps its type." : undefined}
        required
      />
      <DateField control={form.control} name="validFrom" label="Valid from" required />
      <DateField control={form.control} name="validUntil" label="Valid until" />
      <Field
        variant="number"
        control={form.control}
        name="waitingPeriodValue"
        label="Waiting period after joining"
        min={0}
        max={999}
      />
      <Field
        variant="select"
        control={form.control}
        name="waitingPeriodUnit"
        label="Waiting period unit"
        options={periods}
      />
    </FormSection>
  );
}

function PaidTerms({ form }: { form: UseFormReturn<PolicyValues> }) {
  const type = useWatch({ control: form.control, name: "type" });
  const reset = useWatch({ control: form.control, name: "resetFrequency" });
  if (type !== LeavePolicyType.paid) return null;
  return (
    <FormSection
      title="Paid leave terms"
      description="Changes recalculate everyone’s balance, including grants for past periods."
    >
      <Field
        variant="number"
        control={form.control}
        name="entitlementDays"
        label="Days per leave year"
        min={0.01}
        max={366}
        step={0.01}
        required
      />
      <Field
        variant="select"
        control={form.control}
        name="accrualFrequency"
        label="Accrual"
        options={accruals}
        required
      />
      <Field
        variant="select"
        control={form.control}
        name="grantTiming"
        label="Grant timing"
        options={timing}
      />
      <Field
        variant="select"
        control={form.control}
        name="resetFrequency"
        label="Reset"
        options={resets}
      />
      {reset === ResetFrequency.yearly && (
        <Field
          variant="number"
          control={form.control}
          name="carryForwardDays"
          label="Carry-forward cap"
          min={0}
          max={366}
          step={0.01}
        />
      )}
    </FormSection>
  );
}

function PolicyForm({ policy }: { policy?: PolicyResponse }) {
  const router = useRouter();
  const leave = () => router.push(routes.admin.leavePolicies);
  const form = useForm<PolicyValues>({
    resolver: zodResolver(policySchema),
    defaultValues: defaults(policy),
  });
  const discard = useDiscardChanges(form.formState.isDirty, leave);
  const create = useCreateLeavePolicy();
  const update = useUpdateLeavePolicy();
  const invalidate = useInvalidateLeave();
  async function save(value: PolicyValues) {
    const data = toPolicyRequest(value);
    try {
      const saved = policy
        ? await update.mutateAsync({ id: policy.id, data })
        : await create.mutateAsync({ data });
      await invalidate({ policyId: saved.id });
      notify.success(policy ? "Leave policy saved." : "Leave policy added.");
      leave();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }
  return (
    <form
      className="grid gap-7"
      noValidate
      onSubmit={(event) => void form.handleSubmit(save)(event)}
    >
      <PolicyDetails form={form} locked={policy?.typeLocked ?? false} />
      <PaidTerms form={form} />
      <LeavePolicyAudience form={form} policy={policy} />
      <FormError message={form.formState.errors.root?.["server"]?.message} />
      <FormActions
        pending={form.formState.isSubmitting}
        submitLabel="Save policy"
        onCancel={discard.cancel}
      />
      {discard.dialog}
    </form>
  );
}

export function LeavePolicyPage({ id }: { id?: string }) {
  const policy = useGetLeavePolicy(id ?? "", { query: { enabled: id !== undefined } });
  if (id && policy.isPending) return <PageSkeleton />;
  return (
    <Page>
      <PageHeader title={id ? "Edit leave policy" : "New leave policy"} />
      {id && policy.isError ? (
        <ErrorState error={policy.error} onRetry={() => void policy.refetch()} />
      ) : (
        <PolicyForm policy={policy.data} />
      )}
    </Page>
  );
}
