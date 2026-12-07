"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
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
  AccountKind,
  EmploymentEndReason,
  type EndEmploymentRequest,
  type GetEmployeeProfileResponse,
} from "@/lib/api/generated/model";
import {
  useChangeAccountKind,
  useChangeWorkEmail,
  useEndEmployment,
} from "@/lib/api/generated/people/people";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidatePeople } from "../hooks/use-invalidate-people";
import { accountKindLabels, endReasonLabels, optionsOf } from "../labels";
import {
  type AccountKindValues,
  accountKindSchema,
  chosenManager,
  type EndEmploymentValues,
  endEmploymentSchema,
  keepValue,
  noneValue,
  type WorkEmailValues,
  workEmailSchema,
} from "../schemas";
import { ManagerPicker } from "./person-form-fields";

type DialogProps = { profile: GetEmployeeProfileResponse; onClose: () => void };

const closeOn = (onClose: () => void) => (open: boolean) => (open ? undefined : onClose());

/** "Change work email" (PPL-05): the sign-in name, unique in the Organization. */
export function WorkEmailDialog({ profile, onClose }: DialogProps) {
  const invalidate = useInvalidatePeople(profile.id);
  const change = useChangeWorkEmail({ mutation: { onSuccess: invalidate } });
  const form = useForm({
    resolver: zodResolver(workEmailSchema),
    defaultValues: { workEmail: profile.workEmail } satisfies WorkEmailValues,
  });
  async function submit(values: WorkEmailValues) {
    try {
      await change.mutateAsync({ id: profile.id, data: values });
      notify.success("Work email changed.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }
  return (
    <FormDialog
      open
      size="sm"
      onOpenChange={closeOn(onClose)}
      title="Change work email"
      description={`${profile.name} signs in with the new address.`}
      form={form}
      onSubmit={submit}
      submitLabel="Change work email"
    >
      <Field
        variant="text"
        type="email"
        control={form.control}
        name="workEmail"
        label="Work email"
        required
      />
    </FormDialog>
  );
}

/** "Change account kind" (PPL-49, PPL-86, M04). */
export function AccountKindDialog({ profile, onClose }: DialogProps) {
  const invalidate = useInvalidatePeople(profile.id);
  const change = useChangeAccountKind({ mutation: { onSuccess: invalidate } });
  const form = useForm({
    resolver: zodResolver(accountKindSchema),
    defaultValues: { kind: profile.accountKind } satisfies AccountKindValues,
  });
  async function submit(values: AccountKindValues) {
    try {
      await change.mutateAsync({ id: profile.id, data: values });
      notify.success("Account kind changed.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }
  return (
    <FormDialog
      open
      size="sm"
      onOpenChange={closeOn(onClose)}
      title="Change account kind"
      description="An Admin manages the organization. Changing an Admin to Employee also removes the compensation permission."
      form={form}
      onSubmit={submit}
      submitLabel="Change account kind"
    >
      <Field
        variant="select"
        control={form.control}
        name="kind"
        label="Account kind"
        options={optionsOf(AccountKind, accountKindLabels)}
        required
      />
    </FormDialog>
  );
}

type EndForm = UseFormReturn<EndEmploymentValues, unknown, EndEmploymentRequest>;

// One direct report's new manager (PPL-81): kept, none, or a chosen person.
function Reassignment({
  form,
  index,
  report,
  leaving,
}: {
  form: EndForm;
  index: number;
  report: { id: string; name: string };
  leaving: { id: string; name: string };
}) {
  const [mode, setMode] = useState<"keep" | "none" | "person">("keep");
  const name = `reassignments.${index}.reportingManagerId` as const;
  const chosen = useWatch({ control: form.control, name });
  const choose = (next: string) => {
    if (next === "keep" || next === "none" || next === "person") {
      setMode(next);
      form.setValue(name, next === "none" ? noneValue : keepValue);
    }
  };
  return (
    <div className="flex flex-col gap-2">
      <span className="text-sm font-medium">{report.name}</span>
      <Select value={mode} onValueChange={choose}>
        <SelectTrigger aria-label={`New reporting manager for ${report.name}`}>
          <SelectValue />
        </SelectTrigger>
        <SelectContent>
          <SelectItem value="keep">Keep {leaving.name} until the end date</SelectItem>
          <SelectItem value="none">No manager</SelectItem>
          <SelectItem value="person">Choose a new manager</SelectItem>
        </SelectContent>
      </Select>
      {mode === "person" && (
        <ManagerPicker
          label={`New reporting manager for ${report.name}`}
          value={chosenManager(chosen)}
          initial={null}
          excludeIds={[leaving.id, report.id]}
          onChange={(id) => form.setValue(name, id ?? keepValue)}
        />
      )}
    </div>
  );
}

/** "End employment", or a change of the recorded end date (PPL-80, PPL-81, PPL-84). */
export function EndEmploymentDialog({ profile, onClose }: DialogProps) {
  const invalidate = useInvalidatePeople(profile.id);
  const end = useEndEmployment({ mutation: { onSuccess: invalidate } });
  const form = useForm({
    resolver: zodResolver(endEmploymentSchema),
    defaultValues: {
      endDate: profile.endDate ?? "",
      reason: profile.endReason ?? undefined,
      note: "",
      reassignments: profile.directReports.map((r) => ({
        employeeId: r.id,
        reportingManagerId: keepValue,
      })),
    },
  });
  const changing = profile.endDate !== null;
  async function submit(values: EndEmploymentRequest) {
    try {
      await end.mutateAsync({ id: profile.id, data: values });
      notify.success(changing ? "End date changed." : "Employment ended.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }
  return (
    <FormDialog
      open
      onOpenChange={closeOn(onClose)}
      title={changing ? "Change end date" : `End employment of ${profile.name}`}
      description="From the day after the last working day the person cannot sign in."
      form={form}
      onSubmit={submit}
      submitLabel={changing ? "Change end date" : "End employment"}
    >
      <DateField control={form.control} name="endDate" label="Last working day" required />
      <Field
        variant="select"
        control={form.control}
        name="reason"
        label="Reason"
        options={optionsOf(EmploymentEndReason, endReasonLabels)}
        required
      />
      <Field variant="textarea" control={form.control} name="note" label="Note" />
      {profile.directReports.length > 0 && (
        <fieldset className="flex flex-col gap-4">
          <legend className="mb-2 text-sm font-medium">Direct reports</legend>
          {profile.directReports.map((report, index) => (
            <Reassignment
              key={report.id}
              form={form}
              index={index}
              report={report}
              leaving={profile}
            />
          ))}
        </fieldset>
      )}
    </FormDialog>
  );
}
