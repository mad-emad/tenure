import type { FieldOption } from "@/components/shared/field";
import type { Status } from "@/components/shared/status-tones";
import type { TabItem } from "@/components/shared/url-tabs";
import {
  type ComponentCalculation,
  ListLoansStatus,
  ListSalaryComponentsKind,
  type LoanStatus,
  type PaymentMethod,
  type SalaryComponentKind,
} from "@/lib/api/generated/model";

// Human-readable labels for Compensation and Loans enums (02-rules/compensation-and-loans.md).

export const componentKindLabels: Record<SalaryComponentKind, string> = {
  earning: "Earning",
  deduction: "Deduction",
  benefit: "Benefit",
};

export const componentKindOptions: FieldOption[] = [
  { value: ListSalaryComponentsKind.earning, label: componentKindLabels.earning },
  { value: ListSalaryComponentsKind.deduction, label: componentKindLabels.deduction },
  { value: ListSalaryComponentsKind.benefit, label: componentKindLabels.benefit },
];

export const componentKindTabs: TabItem[] = [
  { value: "all", label: "All" },
  { value: ListSalaryComponentsKind.earning, label: "Earnings" },
  { value: ListSalaryComponentsKind.deduction, label: "Deductions" },
  { value: ListSalaryComponentsKind.benefit, label: "Benefits" },
];

export const paymentMethodLabels: Record<PaymentMethod, string> = {
  bankTransfer: "Bank transfer",
  cash: "Cash",
  cheque: "Cheque",
  other: "Other",
};

export const paymentMethodOptions: FieldOption[] = [
  { value: "bankTransfer", label: paymentMethodLabels.bankTransfer },
  { value: "cash", label: paymentMethodLabels.cash },
  { value: "cheque", label: paymentMethodLabels.cheque },
  { value: "other", label: paymentMethodLabels.other },
];

const calculationLabels: Record<ComponentCalculation, string> = {
  flat: "Flat amount",
  percentage: "Percentage of basic salary",
};

export const calculationOptions: FieldOption[] = [
  { value: "flat", label: calculationLabels.flat },
  { value: "percentage", label: calculationLabels.percentage },
];

/** Every loan status maps to a row in the shared status table (UI-25). */
export const loanStatuses = {
  waiting: "waiting",
  approved: "approved",
  paidOut: "paidOut",
  completed: "completed",
  rejected: "rejected",
} as const satisfies Record<LoanStatus, Status>;

export const loanStatusTabs: TabItem[] = [
  { value: "all", label: "All" },
  { value: ListLoansStatus.waiting, label: "Waiting" },
  { value: ListLoansStatus.approved, label: "Approved" },
  { value: ListLoansStatus.paidOut, label: "Paid out" },
  { value: ListLoansStatus.completed, label: "Completed" },
  { value: ListLoansStatus.rejected, label: "Rejected" },
];

const percentageFormat = new Intl.NumberFormat("en-US", { maximumFractionDigits: 2 });

/** "10%" or "7.5%" for a percentage component line (COMP-32). */
export function formatPercentage(percentage: number): string {
  return `${percentageFormat.format(percentage)}%`;
}

/** "December 2026" from an ISO month start (`2026-12-01`), pinned to UTC (COMP-30). */
export function formatMonthYear(monthStart: string): string {
  const year = Number(monthStart.slice(0, 4));
  const month = Number(monthStart.slice(5, 7));
  return new Intl.DateTimeFormat("en-US", {
    month: "long",
    year: "numeric",
    timeZone: "UTC",
  }).format(new Date(Date.UTC(year, month - 1, 1)));
}
