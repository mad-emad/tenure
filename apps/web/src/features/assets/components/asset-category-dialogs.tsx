"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { TagColorField } from "@/components/shared/tag-color-field";
import {
  useCreateAssetCategory,
  useCreateAssetType,
  useDeleteAssetCategory,
  useDeleteAssetType,
  useListAssetCategoryOptions,
  useUpdateAssetCategory,
  useUpdateAssetType,
} from "@/lib/api/generated/assets/assets";
import type { ListAssetCategoriesItem, ListAssetTypesItem } from "@/lib/api/generated/model";
import { applyProblemDetails, problemMessage } from "@/lib/api/problem";
import { useInvalidateAssetCategories } from "../hooks/use-invalidate-assets";
import { assetIcons } from "../labels";
import {
  type AssetCategoryFormValues,
  assetCategorySchema,
  type AssetTypeFormValues,
  assetTypeSchema,
} from "../schemas";

const iconOptions = assetIcons.map((value) => ({ value, label: value.replaceAll("-", " ") }));

export function AssetCategoryFormDialog({
  category,
  onClose,
}: {
  category: ListAssetCategoriesItem | null;
  onClose: () => void;
}) {
  const invalidate = useInvalidateAssetCategories();
  const create = useCreateAssetCategory();
  const update = useUpdateAssetCategory();
  const form = useForm<AssetCategoryFormValues>({
    resolver: zodResolver(assetCategorySchema),
    defaultValues: {
      name: category?.name ?? "",
      description: category?.description ?? "",
    },
  });

  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={category === null ? "Add category" : "Edit category"}
      submitLabel={category === null ? "Add category" : "Save category"}
      form={form}
      onSubmit={async (data) => {
        try {
          if (category === null) {
            const saved = await create.mutateAsync({ data });
            await invalidate({ categoryId: saved.id });
            notify.success("Asset category added.");
          } else {
            await update.mutateAsync({ id: category.id, data });
            await invalidate({ categoryId: category.id });
            notify.success("Asset category saved.");
          }
          onClose();
        } catch (error) {
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field control={form.control} name="name" variant="text" label="Name" required />
      <Field control={form.control} name="description" variant="textarea" label="Description" />
    </FormDialog>
  );
}

export function DeleteAssetCategoryDialog({
  category,
  onClose,
}: {
  category: ListAssetCategoriesItem;
  onClose: () => void;
}) {
  const invalidate = useInvalidateAssetCategories();
  const remove = useDeleteAssetCategory();
  return (
    <ConfirmDialog
      open
      variant="typed"
      recordName={category.name}
      onOpenChange={(open) => {
        remove.reset();
        if (!open) onClose();
      }}
      title={`Delete category ${category.name}?`}
      description="A category cannot be deleted while it still contains asset types."
      confirmLabel="Delete category"
      pending={remove.isPending}
      error={remove.isError ? problemMessage(remove.error, "category") : undefined}
      onConfirm={async () => {
        await remove.mutateAsync({ id: category.id });
        await invalidate({ categoryId: category.id });
        notify.success("Asset category deleted.");
      }}
    />
  );
}

function defaultTypeValues(type: ListAssetTypesItem | null): AssetTypeFormValues {
  if (type === null) {
    return { assetCategoryId: "", name: "", description: "", icon: "laptop", color: "blue" };
  }
  return {
    assetCategoryId: type.assetCategoryId,
    name: type.name,
    description: type.description,
    icon: assetIcons.find((i) => i === type.icon) ?? "laptop",
    color: type.color,
  };
}

export function AssetTypeFormDialog({
  type,
  onClose,
}: {
  type: ListAssetTypesItem | null;
  onClose: () => void;
}) {
  const invalidate = useInvalidateAssetCategories();
  const create = useCreateAssetType();
  const update = useUpdateAssetType();
  const categories = useListAssetCategoryOptions();
  const isNew = type === null;
  const form = useForm<AssetTypeFormValues>({
    resolver: zodResolver(assetTypeSchema),
    defaultValues: defaultTypeValues(type),
  });

  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={isNew ? "Add asset type" : "Edit asset type"}
      submitLabel={isNew ? "Add type" : "Save type"}
      form={form}
      onSubmit={async (data) => {
        try {
          if (isNew) {
            const saved = await create.mutateAsync({ data });
            await invalidate({ typeId: saved.id });
            notify.success("Asset type added.");
          } else {
            await update.mutateAsync({ id: type.id, data });
            await invalidate({ typeId: type.id });
            notify.success("Asset type saved.");
          }
          onClose();
        } catch (error) {
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field
        control={form.control}
        name="assetCategoryId"
        variant="select"
        label="Category"
        placeholder="Choose a category"
        options={(categories.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
        required
      />
      <Field control={form.control} name="name" variant="text" label="Name" required />
      <Field control={form.control} name="description" variant="textarea" label="Description" />
      <Field
        control={form.control}
        name="icon"
        variant="select"
        label="Icon"
        options={iconOptions}
        required
      />
      <Field
        control={form.control}
        name="color"
        variant="custom"
        label="Colour"
        render={(field, control) => (
          <TagColorField {...control} value={field.value} onChange={field.onChange} />
        )}
      />
    </FormDialog>
  );
}

export function DeleteAssetTypeDialog({
  type,
  onClose,
}: {
  type: ListAssetTypesItem;
  onClose: () => void;
}) {
  const invalidate = useInvalidateAssetCategories();
  const remove = useDeleteAssetType();
  return (
    <ConfirmDialog
      open
      variant="typed"
      recordName={type.name}
      onOpenChange={(open) => {
        remove.reset();
        if (!open) onClose();
      }}
      title={`Delete type ${type.name}?`}
      description="A type cannot be deleted while any asset belongs to it."
      confirmLabel="Delete type"
      pending={remove.isPending}
      error={remove.isError ? problemMessage(remove.error, "asset type") : undefined}
      onConfirm={async () => {
        await remove.mutateAsync({ id: type.id });
        await invalidate({ typeId: type.id });
        notify.success("Asset type deleted.");
      }}
    />
  );
}
