"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { type Control, type FieldValues, type Path, useForm, useWatch } from "react-hook-form";
import type { z } from "zod";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import {
  useAddComponentAssignment,
  useListSalaryComponentOptions,
  useUpdateComponentAssignment,
} from "@/lib/api/generated/compensation/compensation";
import type {
  ComponentCalculation,
  PayStructureResponseAssignment,
} from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidatePayStructures } from "../hooks/use-invalidate-compensation";
import { calculationOptions, componentKindLabels } from "../labels";
import {
  type AddComponentAssignmentFormValues,
  addComponentAssignmentSchema,
  type UpdateComponentAssignmentFormValues,
  updateComponentAssignmentSchema,
} from "../schemas";

function CalculationFields<T extends FieldValues & { calculation: ComponentCalculation }>({
  control,
}: {
  control: Control<T>;
}) {
  // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- T constrains calculation, amount and percentage
  const calculationName = "calculation" as Path<T>;
  // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- T constrains amount
  const amountName = "amount" as Path<T>;
  // oxlint-disable-next-line typescript/no-unsafe-type-assertion -- T constrains percentage
  const percentageName = "percentage" as Path<T>;
  const calculation = useWatch({ control, name: calculationName });
  return (
    <>
      <Field
        variant="radio-group"
        control={control}
        name={calculationName}
        label="Calculation"
        options={calculationOptions}
        required
      />
      {calculation === "flat" ? (
        <Field
          variant="number"
          control={control}
          name={amountName}
          label="Monthly amount"
          min={0.01}
          step={0.01}
          required
        />
      ) : (
        <Field
          variant="number"
          control={control}
          name={percentageName}
          label="Percentage of basic salary"
          hint="Between 0.01 and 100."
          min={0.01}
          max={100}
          step={0.01}
          required
        />
      )}
    </>
  );
}

type AddComponentDialogProps = {
  employeeId: string;
  assignedComponentIds: string[];
  onClose: () => void;
};

/** Adds an active salary component to a person's pay structure (COMP-11). */
export function AddComponentAssignmentDialog({
  employeeId,
  assignedComponentIds,
  onClose,
}: AddComponentDialogProps) {
  const invalidate = useInvalidatePayStructures();
  const add = useAddComponentAssignment({ mutation: { onSuccess: invalidate } });
  const optionsQuery = useListSalaryComponentOptions();
  const form = useForm<
    AddComponentAssignmentFormValues,
    unknown,
    z.output<typeof addComponentAssignmentSchema>
  >({
    resolver: zodResolver(addComponentAssignmentSchema),
    defaultValues: { salaryComponentId: "", calculation: "flat", amount: null, percentage: null },
  });
  const assigned = new Set(assignedComponentIds);
  const componentOptions = (optionsQuery.data ?? [])
    .filter((option) => !assigned.has(option.id))
    .map((option) => ({
      value: option.id,
      label: `${option.name} (${componentKindLabels[option.kind]})`,
    }));

  async function submit(values: z.output<typeof addComponentAssignmentSchema>) {
    try {
      await add.mutateAsync({ employeeId, data: values });
      notify.success("Salary component added.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title="Add salary component"
      description="Changes apply from now; no past figures are kept."
      form={form}
      onSubmit={submit}
      submitLabel="Add component"
    >
      <Field
        variant="select"
        control={form.control}
        name="salaryComponentId"
        label="Salary component"
        placeholder={
          optionsQuery.isPending
            ? "Loading components..."
            : componentOptions.length === 0
              ? "No more active components available"
              : "Choose a component"
        }
        options={componentOptions}
        disabled={optionsQuery.isPending || componentOptions.length === 0}
        required
      />
      <CalculationFields control={form.control} />
    </FormDialog>
  );
}

type EditComponentDialogProps = {
  employeeId: string;
  assignment: PayStructureResponseAssignment;
  onClose: () => void;
};

/** Edits an assigned salary component's calculation and figure (COMP-11). */
export function EditComponentAssignmentDialog({
  employeeId,
  assignment,
  onClose,
}: EditComponentDialogProps) {
  const invalidate = useInvalidatePayStructures();
  const update = useUpdateComponentAssignment({ mutation: { onSuccess: invalidate } });
  const form = useForm<
    UpdateComponentAssignmentFormValues,
    unknown,
    z.output<typeof updateComponentAssignmentSchema>
  >({
    resolver: zodResolver(updateComponentAssignmentSchema),
    defaultValues: {
      calculation: assignment.calculation,
      amount: assignment.amount,
      percentage: assignment.percentage,
    },
  });

  async function submit(values: z.output<typeof updateComponentAssignmentSchema>) {
    try {
      await update.mutateAsync({ employeeId, id: assignment.id, data: values });
      notify.success("Salary component updated.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Edit ${assignment.name}`}
      description="Changes apply from now; no past figures are kept."
      form={form}
      onSubmit={submit}
      submitLabel="Save changes"
    >
      <CalculationFields control={form.control} />
    </FormDialog>
  );
}
