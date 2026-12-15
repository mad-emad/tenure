"use client";

import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { TagIcon } from "@solar-icons/react/linear/tag";
import { zodResolver } from "@hookform/resolvers/zod";
import { useRouter } from "next/navigation";
import { useFieldArray, useForm } from "react-hook-form";
import { ErrorState } from "@/components/shared/error-state";
import { Field, FormError } from "@/components/shared/field";
import { FormActions } from "@/components/shared/form-actions";
import { useDiscardChanges } from "@/components/shared/discard-changes";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { EmptyState } from "@/components/shared/empty-state";
import { Button } from "@/components/ui/button";
import {
  useFileExpenseRequest,
  useListExpenseCategoryOptions,
  useUpdateExpenseRequest,
} from "@/lib/api/generated/expenses/expenses";
import type { ExpenseCategoryResponse, ExpenseRequestResponse } from "@/lib/api/generated/model";
import { applyProblemDetails, refreshOnStateChanged } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useInvalidateExpenses } from "../hooks/use-invalidate-expenses";
import { expenseRequestSchema, type ExpenseFormPayload, type ExpenseFormValues } from "../schemas";
import { ExpenseItemFields } from "./expense-item-fields";

const blankItem = {
  title: "",
  categoryId: "",
  spentOn: "",
  amount: 0,
  billNumber: "",
  details: "",
  values: [],
};

function defaultValues(
  request: ExpenseRequestResponse | undefined,
  categories: ExpenseCategoryResponse[],
): ExpenseFormValues {
  if (request === undefined) return { title: "", items: [blankItem] };
  return {
    title: request.title,
    items: request.items.map((item) => ({
      itemId: item.id,
      title: item.title,
      categoryId: item.category.id,
      spentOn: item.spentOn,
      amount: item.amount,
      billNumber: item.billNumber,
      details: item.details,
      values: (categories.find((category) => category.id === item.category.id)?.fields ?? []).map(
        (field) => ({
          fieldId: field.id,
          value: item.values.find((value) => value.fieldId === field.id)?.value ?? "",
        }),
      ),
    })),
  };
}

function ExpenseForm({
  request,
  categories,
  onCancel,
}: {
  request?: ExpenseRequestResponse;
  categories: ExpenseCategoryResponse[];
  onCancel?: () => void;
}) {
  const router = useRouter();
  const form = useForm<ExpenseFormValues, unknown, ExpenseFormPayload>({
    resolver: zodResolver(expenseRequestSchema),
    defaultValues: defaultValues(request, categories),
  });
  const items = useFieldArray({ control: form.control, name: "items" });
  const invalidate = useInvalidateExpenses();
  const file = useFileExpenseRequest();
  const update = useUpdateExpenseRequest();
  const discard = useDiscardChanges(form.formState.isDirty, () => {
    if (onCancel) onCancel();
    else router.push(routes.expenses);
  });

  async function submit(data: ExpenseFormPayload) {
    try {
      const saved = request
        ? await update.mutateAsync({ id: request.id, data })
        : await file.mutateAsync({ data });
      await invalidate(saved.id);
      notify.success(request ? "Expense request saved." : "Expense request submitted.");
      if (onCancel) onCancel();
      else router.push(routes.expense(saved.id));
    } catch (error) {
      applyProblemDetails(form, error);
      if (request) {
        refreshOnStateChanged(error, () => {
          // Refreshing can close the edit view when the request is no longer editable.
          notify.problem(error);
          return invalidate(request.id);
        });
      }
    }
  }

  return (
    <form
      className="grid gap-5"
      noValidate
      onSubmit={(event) => void form.handleSubmit(submit)(event)}
    >
      <Field control={form.control} name="title" variant="text" label="Request title" required />
      {items.fields.map((item, index) => (
        <ExpenseItemFields
          key={item.id}
          index={index}
          form={form}
          categories={categories}
          onRemove={items.fields.length > 1 ? () => items.remove(index) : undefined}
        />
      ))}
      <Button
        type="button"
        variant="outline"
        className="justify-self-start"
        disabled={items.fields.length >= 50}
        onClick={() => items.append(blankItem)}
      >
        <AddCircleIcon aria-hidden />
        Add item
      </Button>
      <FormError message={form.formState.errors.root?.["server"]?.message} />
      <FormActions
        submitLabel={request ? "Save changes" : "Submit expense request"}
        pending={form.formState.isSubmitting}
        onCancel={discard.cancel}
      />
      {discard.dialog}
    </form>
  );
}

export function ExpenseFormPage({
  request,
  onCancel,
}: {
  request?: ExpenseRequestResponse;
  onCancel?: () => void;
}) {
  const categories = useListExpenseCategoryOptions();
  const title = request ? "Edit expense request" : "New expense request";
  if (categories.isPending) return <PageSkeleton />;
  return (
    <Page>
      <PageHeader
        title={title}
        description={
          request
            ? undefined
            : "After submitting, you can attach receipts while the request is waiting."
        }
      />
      {categories.isError ? (
        <ErrorState error={categories.error} onRetry={() => void categories.refetch()} />
      ) : categories.data.length === 0 ? (
        <EmptyState
          icon={TagIcon}
          title="Ask an Admin to add an expense category before filing a request."
        />
      ) : (
        <ExpenseForm request={request} categories={categories.data} onCancel={onCancel} />
      )}
    </Page>
  );
}
