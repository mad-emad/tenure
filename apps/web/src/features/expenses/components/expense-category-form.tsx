"use client";

import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { ArrowUpIcon } from "@solar-icons/react/linear/arrow-up";
import { ArrowDownIcon } from "@solar-icons/react/linear/arrow-down";
import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { zodResolver } from "@hookform/resolvers/zod";
import { type Control, useFieldArray, useForm } from "react-hook-form";
import { ErrorState } from "@/components/shared/error-state";
import { Field } from "@/components/shared/field";
import { FormSheet } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { CardSkeleton } from "@/components/shared/skeletons";
import { TagColorField } from "@/components/shared/tag-color-field";
import { Button } from "@/components/ui/button";
import { Sheet, SheetContent, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import {
  useCreateExpenseCategory,
  useGetExpenseCategory,
  useUpdateExpenseCategory,
} from "@/lib/api/generated/expenses/expenses";
import { CustomFieldType, type ExpenseCategoryResponse } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateExpenseCategories } from "../hooks/use-invalidate-expenses";
import { categoryIcons, type CategoryFormValues, expenseCategorySchema } from "../schemas";

const icons = categoryIcons.map((value) => ({ value, label: value.replaceAll("-", " ") }));
const fieldTypes = [
  { value: CustomFieldType.text, label: "Text" },
  { value: CustomFieldType.number, label: "Number" },
  { value: CustomFieldType.date, label: "Date" },
];

function CategoryCustomFields({ control }: { control: Control<CategoryFormValues> }) {
  const fields = useFieldArray({ name: "fields", control });
  return (
    <>
      <h3 className="font-semibold">Custom fields</h3>
      {fields.fields.map((field, index) => (
        <fieldset key={field.id} className="grid gap-3 rounded-lg border p-3">
          <legend className="px-2">Field {index + 1}</legend>
          <Field
            control={control}
            name={`fields.${index}.name`}
            variant="text"
            label="Field name"
            required
          />
          <Field
            control={control}
            name={`fields.${index}.fieldType`}
            variant="select"
            label="Type"
            options={fieldTypes}
            required
          />
          <Field
            control={control}
            name={`fields.${index}.isMandatory`}
            variant="checkbox"
            label="Required"
          />
          <div className="flex flex-wrap gap-2">
            <Button
              type="button"
              variant="outline"
              disabled={index === 0}
              onClick={() => fields.move(index, index - 1)}
            >
              <ArrowUpIcon aria-hidden />
              Move up
            </Button>
            <Button
              type="button"
              variant="outline"
              disabled={index === fields.fields.length - 1}
              onClick={() => fields.move(index, index + 1)}
            >
              <ArrowDownIcon aria-hidden />
              Move down
            </Button>
            <Button type="button" variant="outline" onClick={() => fields.remove(index)}>
              <TrashBinTrashIcon aria-hidden />
              Remove field
            </Button>
          </div>
        </fieldset>
      ))}
      <Button
        type="button"
        variant="outline"
        disabled={fields.fields.length >= 20}
        onClick={() =>
          fields.append({ name: "", fieldType: CustomFieldType.text, isMandatory: false })
        }
      >
        <AddCircleIcon aria-hidden />
        Add custom field
      </Button>
    </>
  );
}

function CategoryFields({
  category,
  onClose,
}: {
  category?: ExpenseCategoryResponse;
  onClose: () => void;
}) {
  const save = useCreateExpenseCategory();
  const edit = useUpdateExpenseCategory();
  const invalidate = useInvalidateExpenseCategories();
  const form = useForm<CategoryFormValues>({
    resolver: zodResolver(expenseCategorySchema),
    defaultValues: {
      name: category?.name ?? "",
      description: category?.description ?? "",
      icon: categoryIcons.find((name) => name === category?.icon) ?? "receipt",
      color: category?.color ?? "blue",
      fields:
        category?.fields.map((field) => ({
          fieldId: field.id,
          name: field.name,
          fieldType: field.fieldType,
          isMandatory: field.isMandatory,
        })) ?? [],
    },
  });
  return (
    <FormSheet
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={category ? "Edit expense category" : "Add expense category"}
      submitLabel={category ? "Save category" : "Add category"}
      form={form}
      onSubmit={async (data) => {
        try {
          const saved = category
            ? await edit.mutateAsync({ id: category.id, data })
            : await save.mutateAsync({ data });
          await invalidate(saved.id);
          notify.success(category ? "Expense category saved." : "Expense category added.");
          onClose();
        } catch (error) {
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field control={form.control} name="name" variant="text" label="Title" required />
      <Field control={form.control} name="description" variant="textarea" label="Description" />
      <Field
        control={form.control}
        name="icon"
        variant="select"
        label="Icon"
        options={icons}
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
      <CategoryCustomFields control={form.control} />
    </FormSheet>
  );
}

export function ExpenseCategoryForm({ id, onClose }: { id?: string; onClose: () => void }) {
  const record = useGetExpenseCategory(id ?? "", { query: { enabled: id !== undefined } });
  if (id === undefined || record.isSuccess)
    return <CategoryFields category={record.data} onClose={onClose} />;
  return (
    <Sheet
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
    >
      <SheetContent>
        <SheetHeader>
          <SheetTitle>Edit expense category</SheetTitle>
        </SheetHeader>
        {record.isError ? (
          <ErrorState error={record.error} onRetry={() => void record.refetch()} />
        ) : (
          <CardSkeleton />
        )}
      </SheetContent>
    </Sheet>
  );
}
