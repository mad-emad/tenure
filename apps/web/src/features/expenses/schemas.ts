import { z } from "zod";
import {
  CustomFieldType,
  type ExpenseCategoryRequest,
  type ExpenseRequestInput,
  type ApproveExpenseRequestRequest,
  type RejectExpenseRequestRequest,
} from "@/lib/api/generated/model";
import { tagColors } from "@/components/shared/tag-dot";

const name = (max: number) => z.string().trim().min(1, "Enter a title.").max(max);

export const categoryIcons = [
  "receipt",
  "plane",
  "train",
  "car",
  "fuel",
  "bed",
  "utensils",
  "coffee",
  "laptop",
  "smartphone",
  "monitor",
  "wifi",
  "book-open",
  "graduation-cap",
  "briefcase",
  "package",
  "wrench",
  "gift",
] as const;

export const expenseCategorySchema = z.object({
  name: name(100),
  description: z.string().trim().max(500),
  icon: z.enum(categoryIcons),
  color: z.enum(tagColors),
  fields: z
    .array(
      z.object({
        fieldId: z.uuid().optional(),
        name: name(100),
        fieldType: z.enum(CustomFieldType),
        isMandatory: z.boolean(),
      }),
    )
    .max(20),
}) satisfies z.ZodType<ExpenseCategoryRequest>;

const expenseItemSchema = z.object({
  itemId: z.uuid().optional(),
  title: name(200),
  categoryId: z.uuid("Choose a category."),
  spentOn: z.iso.date("Choose the expense date."),
  amount: z
    .number()
    .nullable()
    .refine((amount): amount is number => amount !== null, "Enter an amount.")
    .pipe(
      z
        .number()
        .positive("Enter an amount greater than zero.")
        .max(9_999_999_999.99)
        .refine((amount) => /^\d+(\.\d{1,2})?$/.test(String(amount)), "Use at most two decimals."),
    ),
  billNumber: z.string().trim().max(50),
  details: z.string().trim().max(500),
  values: z
    .array(
      z.object({
        fieldId: z.uuid(),
        value: z
          .string()
          .trim()
          .max(500)
          .nullable()
          .transform((value) => value ?? ""),
      }),
    )
    .max(20),
});

export const expenseRequestSchema = z.object({
  title: name(200),
  items: z.array(expenseItemSchema).min(1, "Add an item.").max(50),
}) satisfies z.ZodType<ExpenseRequestInput>;

export const expenseApprovalSchema = z.object({
  note: z.string().trim().max(500),
}) satisfies z.ZodType<ApproveExpenseRequestRequest>;

export const expenseRejectionSchema = z.object({
  reason: z.string().trim().min(1, "Enter a reason.").max(500),
}) satisfies z.ZodType<RejectExpenseRequestRequest>;

export type ExpenseFormValues = z.input<typeof expenseRequestSchema>;
export type ExpenseFormPayload = z.output<typeof expenseRequestSchema>;
export type CategoryFormValues = z.infer<typeof expenseCategorySchema>;
