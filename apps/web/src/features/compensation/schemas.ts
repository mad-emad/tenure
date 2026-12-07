import { z } from "zod";
import type {
  AddComponentAssignmentRequest,
  ApproveLoanRequest,
  ComponentCalculation,
  LoanRequest,
  LoanTypeRequest,
  PaymentMethod,
  RejectLoanRequest,
  SalaryComponentKind,
  SalaryComponentRequest,
  UpdateComponentAssignmentRequest,
  UpdatePayStructureRequest,
} from "@/lib/api/generated/model";

// The API's limits (02-rules/compensation-and-loans.md, X-12, X-14), repeated for early feedback;
// the API stays the authority. Each schema is typed against the generated request.

const maxMoney = 9_999_999_999.99;

export function hasAtMostTwoDecimals(value: number): boolean {
  return Number.isFinite(value) && Math.round(value * 100) / 100 === value;
}

const componentKinds = [
  "earning",
  "deduction",
  "benefit",
] as const satisfies readonly SalaryComponentKind[];

const paymentMethods = [
  "bankTransfer",
  "cash",
  "cheque",
  "other",
] as const satisfies readonly PaymentMethod[];

const calculations = ["flat", "percentage"] as const satisfies readonly ComponentCalculation[];

const requiredName = z
  .string()
  .trim()
  .min(1, "Enter a name.")
  .max(100, "Use 100 characters or fewer.");

const optionalDescription = z.string().trim().max(500, "Use 500 characters or fewer.");

const positiveMoney = z
  .number()
  .nullable()
  .refine((value): value is number => value !== null, "Enter an amount.")
  .pipe(
    z
      .number()
      .gt(0, "Must be greater than 0.")
      .max(maxMoney, "Amount is too large.")
      .refine(hasAtMostTwoDecimals, "Use at most two decimals."),
  );

const nonNegativeMoney = z
  .number()
  .nullable()
  .refine((value): value is number => value !== null, "Enter a basic salary.")
  .pipe(
    z
      .number()
      .min(0, "Cannot be negative.")
      .max(maxMoney, "Amount is too large.")
      .refine(hasAtMostTwoDecimals, "Use at most two decimals."),
  );

/** COMP-01: name, optional description, kind and active flag. */
export const salaryComponentSchema = z.object({
  name: requiredName,
  description: optionalDescription,
  kind: z.enum(componentKinds, { error: "Choose a kind." }),
  isActive: z.boolean(),
}) satisfies z.ZodType<SalaryComponentRequest>;

export type SalaryComponentFormValues = z.input<typeof salaryComponentSchema>;

/** COMP-10: monthly basic salary (>= 0.00) and payment method. */
export const payStructureSchema = z.object({
  basicSalary: nonNegativeMoney,
  paymentMethod: z.enum(paymentMethods, { error: "Choose a payment method." }),
}) satisfies z.ZodType<UpdatePayStructureRequest>;

export type PayStructureFormValues = z.input<typeof payStructureSchema>;

function validateAssignmentCalculation(
  values: {
    calculation: ComponentCalculation;
    amount: number | null;
    percentage: number | null;
  },
  context: z.RefinementCtx,
) {
  if (values.calculation === "flat") {
    if (values.amount === null) {
      context.addIssue({ code: "custom", path: ["amount"], message: "Enter an amount." });
    } else if (values.amount <= 0) {
      context.addIssue({ code: "custom", path: ["amount"], message: "Must be greater than 0." });
    } else if (values.amount > maxMoney) {
      context.addIssue({ code: "custom", path: ["amount"], message: "Amount is too large." });
    } else if (!hasAtMostTwoDecimals(values.amount)) {
      context.addIssue({
        code: "custom",
        path: ["amount"],
        message: "Use at most two decimals.",
      });
    }
    return;
  }

  if (values.percentage === null) {
    context.addIssue({ code: "custom", path: ["percentage"], message: "Enter a percentage." });
  } else if (values.percentage <= 0 || values.percentage > 100) {
    context.addIssue({
      code: "custom",
      path: ["percentage"],
      message: "Enter a percentage between 0.01 and 100.",
    });
  } else if (!hasAtMostTwoDecimals(values.percentage)) {
    context.addIssue({
      code: "custom",
      path: ["percentage"],
      message: "Use at most two decimals.",
    });
  }
}

/** COMP-11: assigning a salary component as a flat amount or a percentage of basic salary. */
export const addComponentAssignmentSchema = z
  .object({
    salaryComponentId: z.string().min(1, "Choose a salary component."),
    calculation: z.enum(calculations, { error: "Choose how it is calculated." }),
    amount: z.number().nullable(),
    percentage: z.number().nullable(),
  })
  .superRefine(validateAssignmentCalculation)
  .transform((values) => ({
    salaryComponentId: values.salaryComponentId,
    calculation: values.calculation,
    amount: values.calculation === "flat" ? values.amount : null,
    percentage: values.calculation === "percentage" ? values.percentage : null,
  })) satisfies z.ZodType<AddComponentAssignmentRequest>;

export type AddComponentAssignmentFormValues = z.input<typeof addComponentAssignmentSchema>;

/** COMP-11: editing an existing component assignment's calculation and figure. */
export const updateComponentAssignmentSchema = z
  .object({
    calculation: z.enum(calculations, { error: "Choose how it is calculated." }),
    amount: z.number().nullable(),
    percentage: z.number().nullable(),
  })
  .superRefine(validateAssignmentCalculation)
  .transform((values) => ({
    calculation: values.calculation,
    amount: values.calculation === "flat" ? values.amount : null,
    percentage: values.calculation === "percentage" ? values.percentage : null,
  })) satisfies z.ZodType<UpdateComponentAssignmentRequest>;

export type UpdateComponentAssignmentFormValues = z.input<typeof updateComponentAssignmentSchema>;

/** LOAN-01: loan type name, optional description and active flag. */
export const loanTypeSchema = z.object({
  name: requiredName,
  description: optionalDescription,
  isActive: z.boolean(),
}) satisfies z.ZodType<LoanTypeRequest>;

export type LoanTypeFormValues = z.input<typeof loanTypeSchema>;

/** LOAN-10, LOAN-11: requesting or editing a Waiting loan. */
export const loanSchema = z.object({
  loanTypeId: z.string().min(1, "Choose a loan type."),
  amount: positiveMoney,
  reason: z.string().trim().min(1, "Enter a reason.").max(1000, "Use 1,000 characters or fewer."),
}) satisfies z.ZodType<LoanRequest>;

export type LoanFormValues = z.input<typeof loanSchema>;

/** LOAN-15: approving a Waiting loan with an optional note. */
export const approveLoanSchema = z.object({
  note: z.string().trim().max(500, "Use 500 characters or fewer."),
}) satisfies z.ZodType<ApproveLoanRequest>;

export type ApproveLoanFormValues = z.input<typeof approveLoanSchema>;

/** LOAN-16: rejecting a Waiting loan requires a reason. */
export const rejectLoanSchema = z.object({
  reason: z.string().trim().min(1, "Say why.").max(500, "Use 500 characters or fewer."),
}) satisfies z.ZodType<RejectLoanRequest>;

export type RejectLoanFormValues = z.input<typeof rejectLoanSchema>;
