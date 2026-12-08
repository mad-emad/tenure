"use client";

import { useState } from "react";
import { useWatch } from "react-hook-form";
import { MultiSelect } from "@/components/shared/combobox";
import { Field, FormSection } from "@/components/shared/field";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { AudienceScope, type PolicyResponse } from "@/lib/api/generated/model";
import {
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import { useListEmployees } from "@/lib/api/generated/people/people";
import type { PolicyForm } from "../schemas";

const scopes = [
  { value: AudienceScope.everyone, label: "Everyone" },
  { value: AudienceScope.company, label: "Companies" },
  { value: AudienceScope.department, label: "Departments" },
  { value: AudienceScope.employees, label: "Named people" },
];

type Audience = NonNullable<PolicyResponse["audience"]>;

function Members({
  form,
  initial,
  scope,
}: {
  form: PolicyForm;
  initial: Audience;
  scope: AudienceScope;
}) {
  const [q, setQ] = useState("");
  const [known, setKnown] = useState(initial);
  const company = useListCompanyOptions({ query: { enabled: scope === AudienceScope.company } });
  const department = useListDepartmentOptions({
    query: { enabled: scope === AudienceScope.department },
  });
  const people = useListEmployees(
    { q, pageSize: 25 },
    { query: { enabled: scope === AudienceScope.employees } },
  );
  const result =
    scope === AudienceScope.company
      ? company.data
      : scope === AudienceScope.department
        ? department.data
        : people.data?.items;
  const index = new Map([...known, ...(result ?? [])].map((member) => [member.id, member]));
  const options = [...index.values()].map((member) => ({ value: member.id, label: member.name }));
  return (
    <Field
      variant="custom"
      control={form.control}
      name="audienceIds"
      label="People or groups"
      required
      render={(field, props) => (
        <MultiSelect
          {...props}
          options={options}
          value={field.value}
          onSearch={scope === AudienceScope.employees ? setQ : undefined}
          onChange={(ids) => {
            field.onChange(ids);
            setKnown(
              ids.flatMap((id) => {
                const member = index.get(id);
                return member ? [member] : [];
              }),
            );
          }}
        />
      )}
    />
  );
}

export function LeavePolicyAudience({
  form,
  policy,
}: {
  form: PolicyForm;
  policy?: PolicyResponse;
}) {
  const scope = useWatch({ control: form.control, name: "audienceScope" });
  return (
    <FormSection
      title="Audience"
      description="Balances follow each person's current company and department."
    >
      <Field
        variant="custom"
        control={form.control}
        name="audienceScope"
        label="Applies to"
        required
        render={(field, control) => (
          <Select
            name={field.name}
            value={field.value}
            onValueChange={(value) => {
              field.onChange(value);
              form.setValue("audienceIds", [], { shouldDirty: true });
            }}
          >
            <SelectTrigger {...control} ref={field.ref} onBlur={field.onBlur}>
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {scopes.map((option) => (
                <SelectItem key={option.value} value={option.value}>
                  {option.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        )}
      />
      {scope !== AudienceScope.everyone && (
        <Members
          key={scope}
          form={form}
          scope={scope}
          initial={policy?.audienceScope === scope ? policy.audience : []}
        />
      )}
    </FormSection>
  );
}
