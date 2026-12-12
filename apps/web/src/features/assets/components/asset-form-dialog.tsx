"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { type UseFormReturn, useForm, useWatch } from "react-hook-form";
import { DateField } from "@/components/shared/date-fields";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  useCreateAsset,
  useListAssetCategoryOptions,
  useListAssetTypeOptions,
  useUpdateAsset,
} from "@/lib/api/generated/assets/assets";
import { AssetCondition } from "@/lib/api/generated/model";
import { applyProblemDetails, refreshOnStateChanged } from "@/lib/api/problem";
import { useInvalidateAssets } from "../hooks/use-invalidate-assets";
import { assetConditionOptions } from "../labels";
import { type AssetFormInput, type AssetFormOutput, assetSchema } from "../schemas";

// Every field the form edits is required, so a caller holding less (a list row without the
// description) cannot open it and save a blank over the stored value (AST-12).
export type EditableAsset = {
  id: string;
  assetCategoryId: string;
  assetTypeId: string;
  tag: string;
  name: string;
  description: string;
  purchasedOn: string;
  warrantyExpiresOn: string | null;
  condition: AssetCondition;
};

function defaultValuesFor(asset: EditableAsset | null): AssetFormInput {
  if (asset === null) {
    return {
      assetCategoryId: "",
      assetTypeId: "",
      tag: "",
      name: "",
      description: "",
      purchasedOn: null,
      warrantyExpiresOn: null,
      condition: AssetCondition.new,
    };
  }
  return {
    assetCategoryId: asset.assetCategoryId,
    assetTypeId: asset.assetTypeId,
    tag: asset.tag,
    name: asset.name,
    description: asset.description,
    purchasedOn: asset.purchasedOn,
    warrantyExpiresOn: asset.warrantyExpiresOn,
    condition: asset.condition,
  };
}

function CategoryAndTypeFields({
  form,
}: {
  form: UseFormReturn<AssetFormInput, unknown, AssetFormOutput>;
}) {
  const categories = useListAssetCategoryOptions();
  const selectedCategoryId = useWatch({ control: form.control, name: "assetCategoryId" });
  const types = useListAssetTypeOptions(
    selectedCategoryId ? { assetCategoryId: selectedCategoryId } : undefined,
    { query: { enabled: selectedCategoryId !== "" } },
  );
  const categoryOptions = (categories.data ?? []).map((c) => ({ value: c.id, label: c.name }));
  const typeOptions = (types.data ?? []).map((t) => ({ value: t.id, label: t.name }));

  return (
    <div className="grid gap-4 sm:grid-cols-2">
      <Field
        control={form.control}
        name="assetCategoryId"
        variant="custom"
        label="Category"
        required
        render={(field, control) => (
          <Select
            name={field.name}
            value={field.value}
            onValueChange={(next) => {
              field.onChange(next);
              form.setValue("assetTypeId", "");
            }}
          >
            <SelectTrigger {...control} ref={field.ref} onBlur={field.onBlur}>
              <SelectValue placeholder="Choose a category" />
            </SelectTrigger>
            <SelectContent>
              {categoryOptions.map((option) => (
                <SelectItem key={option.value} value={option.value}>
                  {option.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        )}
      />
      <Field
        control={form.control}
        name="assetTypeId"
        variant="select"
        label="Type"
        placeholder={selectedCategoryId ? "Choose a type" : "Choose a category first"}
        options={typeOptions}
        disabled={selectedCategoryId === ""}
        required
      />
    </div>
  );
}

function AssetFormFields({
  form,
}: {
  form: UseFormReturn<AssetFormInput, unknown, AssetFormOutput>;
}) {
  return (
    <>
      <CategoryAndTypeFields form={form} />
      <div className="grid gap-4 sm:grid-cols-2">
        <Field
          control={form.control}
          name="tag"
          variant="text"
          label="Asset tag"
          placeholder="NSL-LAP14-001"
          required
        />
        <Field
          control={form.control}
          name="condition"
          variant="select"
          label="Condition"
          options={assetConditionOptions}
          required
        />
      </div>
      <Field control={form.control} name="name" variant="text" label="Name" required />
      <Field control={form.control} name="description" variant="textarea" label="Description" />
      <div className="grid gap-4 sm:grid-cols-2">
        <DateField control={form.control} name="purchasedOn" label="Purchase date" required />
        <DateField control={form.control} name="warrantyExpiresOn" label="Warranty end date" />
      </div>
    </>
  );
}

export function AssetFormDialog({
  asset,
  onClose,
}: {
  asset: EditableAsset | null;
  onClose: () => void;
}) {
  const invalidate = useInvalidateAssets();
  const create = useCreateAsset();
  const update = useUpdateAsset();
  const isNew = asset === null;

  const form = useForm<AssetFormInput, unknown, AssetFormOutput>({
    resolver: zodResolver(assetSchema),
    defaultValues: defaultValuesFor(asset),
  });

  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={isNew ? "Add asset" : "Edit asset"}
      description={
        isNew
          ? "New assets start available and unassigned."
          : "Edit descriptive details and condition. Status and holder change through asset actions."
      }
      submitLabel={isNew ? "Add asset" : "Save asset"}
      form={form}
      onSubmit={async (data) => {
        try {
          if (isNew) {
            const created = await create.mutateAsync({ data });
            await invalidate({ id: created.id });
            notify.success("Asset added.");
          } else {
            await update.mutateAsync({ id: asset.id, data });
            await invalidate({ id: asset.id });
            notify.success("Asset saved.");
          }
          onClose();
        } catch (error) {
          refreshOnStateChanged(error, () => invalidate(isNew ? undefined : { id: asset.id }));
          applyProblemDetails(form, error);
        }
      }}
    >
      <AssetFormFields form={form} />
    </FormDialog>
  );
}
