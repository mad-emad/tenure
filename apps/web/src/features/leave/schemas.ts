import type { UseFormReturn } from "react-hook-form";
import { z } from "zod";
import { tagColors } from "@/components/shared/tag-dot";
import {
  NullableOfAccrualFrequency as AccrualFrequency,
  AudienceScope,
  DayHalf,
  NullableOfGrantTiming as GrantTiming,
  LeavePolicyType,
  NullableOfResetFrequency as ResetFrequency,
  WaitingPeriodUnit,
  type AdjustLeaveBalanceRequest,
  type ApproveLeaveRequestRequest,
  type CancelLeaveRequestRequest,
  type RejectLeaveRequestRequest,
  type LeaveRequestInput,
  type PolicyRequest,
} from "@/lib/api/generated/model";

export const leaveRequestSchema = z
  .object({
    leavePolicyId: z.uuid("Choose a leave policy."),
    startDate: z.iso.date("Choose the first date."),
    endDate: z.iso.date("Choose the last date."),
    portions: z.array(z.object({ date: z.iso.date(), half: z.enum(DayHalf) })).max(366),
    reason: z.string().trim().max(500),
  })
  .refine((data) => data.endDate >= data.startDate, {
    path: ["endDate"],
    message: "Choose an end date on or after the start.",
  }) satisfies z.ZodType<LeaveRequestInput>;

export type LeaveRequestValues = z.infer<typeof leaveRequestSchema>;

export function withinRange(data: LeaveRequestValues): LeaveRequestValues {
  return {
    ...data,
    portions: data.portions.filter(({ date }) => date >= data.startDate && date <= data.endDate),
  };
}

const days = z
  .number()
  .min(-366)
  .max(366)
  .refine((value) => /^-?\d+(\.\d{1,2})?$/.test(String(value)), "Use at most two decimals.");

export const policySchema = z
  .object({
    name: z.string().trim().min(1, "Enter the policy name.").max(100),
    description: z.string().trim().max(500),
    color: z.enum(tagColors),
    type: z.enum(LeavePolicyType),
    entitlementDays: days.nullable(),
    accrualFrequency: z.enum(AccrualFrequency).nullable(),
    grantTiming: z.enum(GrantTiming).nullable(),
    resetFrequency: z.enum(ResetFrequency).nullable(),
    carryForwardDays: days.nullable(),
    waitingPeriodValue: z
      .number()
      .nullable()
      .refine((value): value is number => value !== null, "Enter a waiting period (0 to 999).")
      .pipe(z.number().int().min(0).max(999)),
    waitingPeriodUnit: z.enum(WaitingPeriodUnit),
    validFrom: z.iso.date("Choose the start of validity."),
    validUntil: z.union([z.iso.date(), z.literal("")]).nullable(),
    audienceScope: z.enum(AudienceScope),
    audienceIds: z.array(z.uuid()).max(500),
  })
  .superRefine((value, context) => {
    if (value.validUntil && value.validUntil < value.validFrom) {
      context.addIssue({
        code: "custom",
        path: ["validUntil"],
        message: "Use a date on or after the start.",
      });
    }
    if (
      value.type === LeavePolicyType.paid &&
      (value.entitlementDays === null || value.entitlementDays <= 0)
    ) {
      context.addIssue({
        code: "custom",
        path: ["entitlementDays"],
        message: "Enter more than zero days.",
      });
    }
    if (value.carryForwardDays !== null && value.carryForwardDays < 0) {
      context.addIssue({
        code: "custom",
        path: ["carryForwardDays"],
        message: "Enter zero or more days.",
      });
    }
    if (value.audienceScope !== AudienceScope.everyone && value.audienceIds.length === 0) {
      context.addIssue({ code: "custom", path: ["audienceIds"], message: "Choose at least one." });
    }
  }) satisfies z.ZodType<PolicyRequest>;

export type PolicyValues = z.input<typeof policySchema>;
export type PolicyPayload = z.output<typeof policySchema>;
export type PolicyForm = UseFormReturn<PolicyValues, unknown, PolicyPayload>;

export function toPolicyRequest(value: PolicyPayload): PolicyRequest {
  const paid = value.type === LeavePolicyType.paid;
  return {
    ...value,
    validUntil: value.validUntil || null,
    entitlementDays: paid ? value.entitlementDays : null,
    accrualFrequency: paid ? value.accrualFrequency : null,
    grantTiming: paid ? value.grantTiming : null,
    resetFrequency: paid ? value.resetFrequency : null,
    carryForwardDays:
      paid && value.resetFrequency === ResetFrequency.yearly ? value.carryForwardDays : null,
    audienceIds: value.audienceScope === AudienceScope.everyone ? [] : value.audienceIds,
  };
}

export function leaveDecisionSchema(needsNote: boolean) {
  return z.object({
    note: z
      .string()
      .trim()
      .min(needsNote ? 1 : 0, "Enter a reason.")
      .max(500),
  }) satisfies z.ZodType<
    ApproveLeaveRequestRequest & RejectLeaveRequestRequest & CancelLeaveRequestRequest
  >;
}

export const adjustmentSchema = z.object({
  balanceDays: z
    .number()
    .nullable()
    .refine((value): value is number => value !== null, "Enter a balance in days.")
    .pipe(days),
  effectiveOn: z.iso.date("Choose an effective date."),
  reason: z.string().trim().min(1, "Enter a reason.").max(500),
}) satisfies z.ZodType<AdjustLeaveBalanceRequest>;
