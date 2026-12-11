"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { type PersonOption, PersonPicker } from "@/components/shared/person-picker";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { PraiseBadge } from "@/lib/api/generated/model";
import { useListDirectory } from "@/lib/api/generated/people/people";
import { useGivePraise } from "@/lib/api/generated/praise/praise";
import { applyProblemDetails } from "@/lib/api/problem";
import { useSession } from "@/lib/session/session-provider";
import { praiseBadgeOptions } from "../badges";
import { useInvalidatePraise } from "../hooks/use-invalidate-praise";
import {
  type GivePraiseFormPayload,
  type GivePraiseFormValues,
  givePraiseSchema,
} from "../schemas";

export function PraiseFormDialog({
  open,
  onOpenChange,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
}) {
  const { form, changeOpen, onSubmit, picker } = usePraiseForm(open, onOpenChange);
  return (
    <FormDialog
      open={open}
      onOpenChange={changeOpen}
      title="Give praise"
      description="Recognize a colleague publicly with a badge and a short note."
      form={form}
      onSubmit={onSubmit}
      submitLabel="Send praise"
    >
      <Field
        variant="custom"
        control={form.control}
        name="recipientId"
        label="Colleague"
        required
        render={(field, control) => (
          <PersonPicker
            {...control}
            value={picker.selectedPerson}
            onChange={(person) => {
              picker.setSelectedPerson(person);
              field.onChange(person?.id ?? null);
            }}
            people={picker.people}
            onSearch={picker.setSearch}
            loading={picker.directory.isFetching}
            placeholder="Choose a colleague"
          />
        )}
      />
      <Field
        variant="custom"
        control={form.control}
        name="badge"
        label="Badge"
        required
        render={(field, control) => (
          <Select
            name={field.name}
            value={field.value ?? ""}
            onValueChange={(value) => field.onChange(value)}
          >
            <SelectTrigger {...control} ref={field.ref} onBlur={field.onBlur}>
              <SelectValue placeholder="Choose a badge" />
            </SelectTrigger>
            <SelectContent>
              {praiseBadgeOptions.map((option) => (
                <SelectItem key={option.value} value={option.value}>
                  {option.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        )}
      />
      <Field
        variant="textarea"
        control={form.control}
        name="message"
        label="Message"
        required
        placeholder="What did they do that made a difference?"
      />
    </FormDialog>
  );
}

function usePraiseForm(open: boolean, onOpenChange: (open: boolean) => void) {
  const { user } = useSession();
  const [search, setSearch] = useState("");
  const [selectedPerson, setSelectedPerson] = useState<PersonOption | null>(null);

  const directory = useListDirectory({ q: search, pageSize: 25 }, { query: { enabled: open } });
  const givePraise = useGivePraise();
  const invalidate = useInvalidatePraise();

  const form = useForm<GivePraiseFormValues, unknown, GivePraiseFormPayload>({
    resolver: zodResolver(givePraiseSchema),
    defaultValues: {
      recipientId: null,
      badge: PraiseBadge.teamPlayer,
      message: "",
    },
  });

  const people: PersonOption[] = (directory.data?.items ?? [])
    .filter((entry) => entry.id !== user.employeeId)
    .map((entry) => ({
      id: entry.id,
      displayName: entry.name,
      pictureUrl: entry.pictureUrl,
      secondary: entry.jobTitle,
    }));

  function changeOpen(next: boolean) {
    if (!next) {
      form.reset();
      setSearch("");
      setSelectedPerson(null);
    }
    onOpenChange(next);
  }
  async function onSubmit(values: GivePraiseFormPayload) {
    try {
      const created = await givePraise.mutateAsync({ data: values });
      await invalidate(created.id);
      notify.success(`Praise sent to ${created.recipientName}.`);
      changeOpen(false);
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }

  return {
    form,
    changeOpen,
    onSubmit,
    picker: { selectedPerson, setSelectedPerson, people, setSearch, directory },
  };
}
