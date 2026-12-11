"use client";
import { zodResolver } from "@hookform/resolvers/zod";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { type Control, useForm, useWatch } from "react-hook-form";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { MentionInput } from "@/components/shared/mention-input";
import { PersonMultiPicker, type PersonOption } from "@/components/shared/person-picker";
import {
  useCreateAnnouncement,
  useUpdateAnnouncement,
  useListMentionablePeople,
} from "@/lib/api/generated/announcements/announcements";
import { AudienceScope, type AnnouncementResponse } from "@/lib/api/generated/model";
import {
  useListDepartmentOptions,
  useListCompanyOptions,
} from "@/lib/api/generated/organization/organization";
import { useEmployeeSearch } from "@/lib/api/use-employee-search";
import { applyProblemDetails } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useInvalidateAnnouncements } from "../hooks/use-invalidate-announcements";
import { announcementSchema, type AnnouncementValues, mentionNames } from "../schemas";

const scopes = [
  { label: "Everyone", value: AudienceScope.everyone },
  { label: "Companies", value: AudienceScope.company },
  { label: "Departments", value: AudienceScope.department },
  { label: "People", value: AudienceScope.employees },
];

type FormProps = { record?: AnnouncementResponse; close: () => void };
function useAnnouncementForm({ record, close }: FormProps) {
  const router = useRouter();
  const create = useCreateAnnouncement();
  const update = useUpdateAnnouncement();
  const refresh = useInvalidateAnnouncements(record?.id ?? "");
  const form = useForm<AnnouncementValues>({
    resolver: zodResolver(announcementSchema),
    defaultValues: {
      title: record?.title ?? "",
      body: record?.body ?? "",
      audienceScope: record?.audienceScope ?? AudienceScope.everyone,
      audienceIds: record?.audience.map((item) => item.id) ?? [],
    },
  });
  const scope = useWatch({ control: form.control, name: "audienceScope" });
  const ids = useWatch({ control: form.control, name: "audienceIds" });
  const [search, setSearch] = useState("");
  const suggestions = useListMentionablePeople(
    { scope, audienceIds: ids, q: search },
    { query: { enabled: scope === AudienceScope.everyone || ids.length > 0 } },
  );
  async function submit(data: AnnouncementValues) {
    try {
      const saved = record
        ? await update.mutateAsync({ id: record.id, data })
        : await create.mutateAsync({ data });
      await refresh();
      close();
      if (!record) router.push(routes.announcement(saved.id));
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }
  return { form, scope, suggestions, setSearch, submit };
}
export function AnnouncementForm(options: FormProps) {
  const { record, close } = options;
  const { form, scope, suggestions, setSearch, submit } = useAnnouncementForm(options);
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      form={form}
      title={record ? "Edit announcement" : "New announcement"}
      submitLabel={record ? "Save changes" : "Publish"}
      onSubmit={submit}
    >
      <Field variant="text" name="title" label="Title" control={form.control} required />
      <Field
        variant="custom"
        name="audienceScope"
        control={form.control}
        label="Audience"
        render={(field, props) => (
          <div {...props} className="flex flex-wrap gap-3">
            {scopes.map((option) => (
              <label key={option.value} className="flex items-center gap-2 text-sm">
                <input
                  type="radio"
                  name={field.name}
                  checked={field.value === option.value}
                  onChange={() => {
                    field.onChange(option.value);
                    form.setValue("audienceIds", [], { shouldValidate: false });
                    form.clearErrors("audienceIds");
                  }}
                />
                {option.label}
              </label>
            ))}
          </div>
        )}
      />
      {scope !== AudienceScope.everyone ? (
        <Recipients
          key={scope}
          control={form.control}
          scope={scope}
          initial={record?.audienceScope === scope ? record.audience : []}
        />
      ) : null}
      <Field
        variant="custom"
        label="Message"
        name="body"
        required
        control={form.control}
        render={(field, props) => (
          <MentionInput
            {...props}
            value={field.value}
            onChange={field.onChange}
            onBlur={field.onBlur}
            names={mentionNames(record?.mentions ?? [])}
            people={(suggestions.data ?? []).map((person) => ({
              id: person.id,
              displayName: person.name,
              pictureUrl: person.pictureUrl,
              secondary: person.jobTitle,
            }))}
            onSearch={setSearch}
            maxLength={5000}
            rows={6}
          />
        )}
      />
    </FormDialog>
  );
}
function Recipients({
  control,
  scope,
  initial,
}: {
  control: Control<AnnouncementValues>;
  scope: AudienceScope;
  initial: { id: string; name: string }[];
}) {
  const [selected, setSelected] = useState<PersonOption[]>(() =>
    initial.map((item) => ({ id: item.id, displayName: item.name, pictureUrl: null })),
  );
  const employees = useEmployeeSearch();
  const companies = useListCompanyOptions();
  const departments = useListDepartmentOptions();
  const groups = scope === AudienceScope.company ? companies : departments;
  return (
    <Field
      variant="custom"
      name="audienceIds"
      label="Share with"
      control={control}
      required
      render={(field, props) => {
        if (scope === AudienceScope.employees)
          return (
            <PersonMultiPicker
              {...props}
              people={employees.people}
              loading={employees.loading}
              value={selected.filter((person) => field.value.includes(person.id))}
              onSearch={employees.onSearch}
              onChange={(next) => {
                setSelected(next);
                field.onChange(next.map((item) => item.id));
              }}
            />
          );
        return (
          <div {...props} className="grid max-h-48 gap-2 overflow-y-auto">
            {groups.data?.map((group) => (
              <label key={group.id} className="flex items-center gap-2 text-sm">
                <input
                  type="checkbox"
                  checked={field.value.includes(group.id)}
                  onChange={(event) =>
                    field.onChange(
                      event.target.checked
                        ? [...field.value, group.id]
                        : field.value.filter((id) => id !== group.id),
                    )
                  }
                />
                {group.name}
              </label>
            ))}
          </div>
        );
      }}
    />
  );
}
