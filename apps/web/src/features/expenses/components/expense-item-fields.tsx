"use client";

import { type UseFormReturn, useWatch } from "react-hook-form";
import { DateField } from "@/components/shared/date-fields";
import { Field, FormError } from "@/components/shared/field";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import type { ExpenseCategoryResponse } from "@/lib/api/generated/model";
import { useSession } from "@/lib/session/session-provider";
import type { ExpenseFormPayload, ExpenseFormValues } from "../schemas";

type ItemFieldsProps = {
  index: number;
  form: UseFormReturn<ExpenseFormValues, unknown, ExpenseFormPayload>;
  categories: ExpenseCategoryResponse[];
};

function CategoryField({ form, categories, index }: ItemFieldsProps) {
  const prefix = `items.${index}` as const;
  return (
    <Field
      variant="custom"
      control={form.control}
      name={`${prefix}.categoryId`}
      label="Category"
      required
      render={(field, control) => (
        <Select
          name={field.name}
          value={field.value}
          onValueChange={(id) => {
            field.onChange(id);
            const fields = categories.find((option) => option.id === id)?.fields ?? [];
            form.setValue(
              `${prefix}.values`,
              fields.map((definition) => ({
                fieldId: definition.id,
                value: "",
              })),
              { shouldDirty: true },
            );
            form.clearErrors(`${prefix}.values`);
          }}
        >
          <SelectTrigger {...control} ref={field.ref} onBlur={field.onBlur}>
            <SelectValue placeholder="Choose a category" />
          </SelectTrigger>
          <SelectContent>
            {categories.map((option) => (
              <SelectItem key={option.id} value={option.id}>
                {option.name}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      )}
    />
  );
}

function CustomItemFields({
  form,
  index,
  definitions,
}: Omit<ItemFieldsProps, "categories"> & { definitions: ExpenseCategoryResponse["fields"] }) {
  const prefix = `items.${index}` as const;
  return (
    <>
      {definitions.map((definition, fieldIndex) => {
        const name = `${prefix}.values.${fieldIndex}.value` as const;
        const common = {
          name,
          control: form.control,
          label: definition.name,
          required: definition.isMandatory,
        };
        return definition.fieldType === "date" ? (
          <DateField key={definition.id} {...common} />
        ) : (
          <Field
            key={definition.id}
            variant="text"
            {...common}
            hint={
              definition.fieldType === "number"
                ? "Use a period as the decimal separator."
                : undefined
            }
          />
        );
      })}
      <FormError message={form.formState.errors.items?.[index]?.values?.message} />
    </>
  );
}

export function ExpenseItemFields({
  index,
  form,
  categories,
  onRemove,
}: {
  index: number;
  form: UseFormReturn<ExpenseFormValues, unknown, ExpenseFormPayload>;
  categories: ExpenseCategoryResponse[];
  onRemove?: () => void;
}) {
  const { organization } = useSession();
  const prefix = `items.${index}` as const;
  const categoryId = useWatch({ control: form.control, name: `${prefix}.categoryId` });
  const category = categories.find((option) => option.id === categoryId);
  return (
    <fieldset className="grid min-w-0 gap-4 rounded-lg border p-4">
      <legend className="px-2 font-semibold">Item {index + 1}</legend>
      <Field
        variant="text"
        control={form.control}
        name={`${prefix}.title`}
        label="Item title"
        required
      />
      <div className="grid gap-4 sm:grid-cols-2">
        <CategoryField form={form} index={index} categories={categories} />
        <DateField
          control={form.control}
          name={`${prefix}.spentOn`}
          label="Expense date"
          required
        />
        <Field
          variant="number"
          control={form.control}
          name={`${prefix}.amount`}
          label={`Amount (${organization.currency})`}
          step={0.01}
          min={0.01}
          required
        />
        <Field
          variant="text"
          control={form.control}
          name={`${prefix}.billNumber`}
          label="Bill number"
        />
      </div>
      <Field variant="textarea" control={form.control} name={`${prefix}.details`} label="Details" />
      <CustomItemFields form={form} index={index} definitions={category?.fields ?? []} />
      {onRemove && (
        <Button
          type="button"
          variant="outline"
          className="justify-self-start"
          onClick={onRemove}
          aria-label={`Remove item ${index + 1}`}
        >
          Remove item
        </Button>
      )}
    </fieldset>
  );
}
