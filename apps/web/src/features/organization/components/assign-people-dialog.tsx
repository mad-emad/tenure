"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { type PersonOption, PersonMultiPicker } from "@/components/shared/person-picker";
import type { ListDepartmentsItem } from "@/lib/api/generated/model";
import {
  useAssignPeopleToDepartment,
  useGetOrgChart,
} from "@/lib/api/generated/organization/organization";
import { applyProblemDetails } from "@/lib/api/problem";
import { formatCount } from "@/lib/format";
import { useInvalidateDepartments } from "../hooks/use-invalidate-departments";
import { type AssignPeopleFormValues, assignPeopleSchema } from "../schemas";

type AssignPeopleDialogProps = { department: ListDepartmentsItem; onClose: () => void };

// Moves people into a department (ORG-22). The people come from the org chart's list, which holds
// everyone whose employment has not ended with their directory card fields; it is searched here.
export function AssignPeopleDialog({ department, onClose }: AssignPeopleDialogProps) {
  const invalidate = useInvalidateDepartments(department.id);
  const assign = useAssignPeopleToDepartment({ mutation: { onSuccess: invalidate } });
  const chart = useGetOrgChart();
  const [query, setQuery] = useState("");
  const people: PersonOption[] = (chart.data ?? []).map((node) => ({
    id: node.id,
    displayName: node.name,
    pictureUrl: node.pictureUrl,
    secondary: node.department ?? node.jobTitle,
  }));
  const byId = new Map(people.map((person) => [person.id, person]));
  const needle = query.trim().toLocaleLowerCase();
  const found = people.filter((person) => person.displayName.toLocaleLowerCase().includes(needle));
  const form = useForm<AssignPeopleFormValues>({
    resolver: zodResolver(assignPeopleSchema),
    defaultValues: { employeeIds: [] },
  });

  async function submit(values: AssignPeopleFormValues) {
    try {
      await assign.mutateAsync({ id: department.id, data: values });
      notify.success(
        `${formatCount(values.employeeIds.length, "person", "people")} assigned to ${department.name}.`,
      );
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title={`Assign people to ${department.name}`}
      description="Each person leaves their current department."
      form={form}
      onSubmit={submit}
      submitLabel="Assign"
    >
      <Field
        variant="custom"
        control={form.control}
        name="employeeIds"
        label="People"
        required
        render={(field, control) => (
          <PersonMultiPicker
            {...control}
            people={found}
            loading={chart.isPending}
            onSearch={setQuery}
            value={field.value.flatMap((id) => byId.get(id) ?? [])}
            onChange={(chosen) => field.onChange(chosen.map((person) => person.id))}
          />
        )}
      />
    </FormDialog>
  );
}
