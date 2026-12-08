import { z } from "zod";
import { tagColors } from "@/components/shared/tag-dot";
import {
  AssetCondition,
  type AssignAssetRequest,
  type CreateAssetCategoryRequest,
  type CreateAssetRequest,
  type CreateAssetTypeRequest,
  type DisposeAssetRequest,
  type MarkAssetLostRequest,
  type ReturnAssetFromMaintenanceRequest,
  type ReturnAssetRequest,
  type SendAssetToMaintenanceRequest,
  type UpdateAssetCategoryRequest,
  type UpdateAssetRequest,
  type UpdateAssetTypeRequest,
} from "@/lib/api/generated/model";
import { assetIcons } from "./labels";

const requiredName = (max: number, message: string) => z.string().trim().min(1, message).max(max);

export const assetCategorySchema = z.object({
  name: requiredName(100, "Enter a category name."),
  description: z.string().trim().max(500),
}) satisfies z.ZodType<CreateAssetCategoryRequest & UpdateAssetCategoryRequest>;

export const assetTypeSchema = z.object({
  assetCategoryId: z.uuid("Choose a category."),
  name: requiredName(100, "Enter a type name."),
  description: z.string().trim().max(500),
  icon: z.enum(assetIcons, "Choose an icon."),
  color: z.enum(tagColors),
}) satisfies z.ZodType<CreateAssetTypeRequest & UpdateAssetTypeRequest>;

const requiredDate = z
  .string()
  .nullable()
  .refine(
    (value): value is string => value !== null && value.length > 0,
    "Choose the purchase date.",
  )
  .pipe(z.iso.date("Choose the purchase date."));

const optionalDate = z
  .string()
  .nullable()
  .transform((value) => (value === null || value === "" ? null : value))
  .pipe(z.iso.date("Choose a valid warranty date.").nullable());

export const assetSchema = z
  .object({
    assetCategoryId: z.uuid("Choose a category."),
    assetTypeId: z.uuid("Choose a type."),
    tag: requiredName(50, "Enter an asset tag."),
    name: requiredName(100, "Enter an asset name."),
    description: z.string().trim().max(500),
    purchasedOn: requiredDate,
    warrantyExpiresOn: optionalDate,
    condition: z.enum(AssetCondition, "Choose a condition."),
  })
  .refine((data) => data.warrantyExpiresOn === null || data.warrantyExpiresOn >= data.purchasedOn, {
    path: ["warrantyExpiresOn"],
    message: "Warranty end date must be on or after the purchase date.",
  }) satisfies z.ZodType<CreateAssetRequest & UpdateAssetRequest>;

export const assignAssetSchema = z.object({
  holderId: z.uuid("Choose a person."),
  note: z.string().trim().max(500),
}) satisfies z.ZodType<AssignAssetRequest>;

export const returnAssetSchema = z.object({
  condition: z
    .union([z.enum(AssetCondition), z.literal(""), z.null()])
    .transform((value) => (value === "" ? null : value)),
  note: z.string().trim().max(500),
}) satisfies z.ZodType<ReturnAssetRequest>;

export const assetNoteSchema = z.object({
  note: z.string().trim().max(500),
}) satisfies z.ZodType<
  SendAssetToMaintenanceRequest &
    ReturnAssetFromMaintenanceRequest &
    MarkAssetLostRequest &
    DisposeAssetRequest
>;

export type AssetCategoryFormValues = z.infer<typeof assetCategorySchema>;
export type AssetTypeFormValues = z.infer<typeof assetTypeSchema>;
export type AssetFormInput = z.input<typeof assetSchema>;
export type AssetFormOutput = z.output<typeof assetSchema>;
export type AssignAssetFormValues = z.infer<typeof assignAssetSchema>;
export type ReturnAssetFormInput = z.input<typeof returnAssetSchema>;
export type ReturnAssetFormOutput = z.output<typeof returnAssetSchema>;
export type AssetNoteFormValues = z.infer<typeof assetNoteSchema>;
