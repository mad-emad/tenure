"use client";

import { Combobox, type ComboboxOption, MultiSelect } from "./combobox";
import type { FieldControlProps } from "./field-frame";
import { UserCell, type UserCellPerson } from "./user-cell";

export type PersonOption = UserCellPerson & { id: string };

type PersonPickerBase = Partial<FieldControlProps> & {
  /** The current search results; the feature binds them to the employee search (`q`). */
  people: PersonOption[];
  /** Called with each change of the query; the picker calls no API itself. */
  onSearch: (query: string) => void;
  loading?: boolean;
  placeholder?: string;
  disabled?: boolean;
};

// The selected people are kept in the options, so their names show while the results change.
function toOptions(
  people: PersonOption[],
  selected: PersonOption[],
): {
  options: ComboboxOption[];
  byId: Map<string, PersonOption>;
} {
  const byId = new Map<string, PersonOption>();
  for (const person of [...selected, ...people]) {
    byId.set(person.id, person);
  }
  const options = [...byId.values()].map((person) => ({
    value: person.id,
    label: person.displayName,
    description: person.secondary ?? undefined,
  }));
  return { options, byId };
}

export function PersonPicker({
  value,
  onChange,
  people,
  placeholder = "Choose a person",
  ...rest
}: PersonPickerBase & {
  value: PersonOption | null;
  onChange: (person: PersonOption | null) => void;
}) {
  const { options, byId } = toOptions(people, value === null ? [] : [value]);
  return (
    <Combobox
      {...rest}
      placeholder={placeholder}
      searchPlaceholder="Search people"
      emptyText="No one found."
      options={options}
      value={value?.id ?? null}
      onChange={(id) => onChange(id === null ? null : (byId.get(id) ?? null))}
      renderOption={(option) => {
        const person = byId.get(option.value);
        return person === undefined ? option.label : <UserCell person={person} />;
      }}
    />
  );
}

/** @public */
export function PersonMultiPicker({
  value,
  onChange,
  people,
  placeholder = "Choose people",
  ...rest
}: PersonPickerBase & { value: PersonOption[]; onChange: (people: PersonOption[]) => void }) {
  const { options, byId } = toOptions(people, value);
  return (
    <MultiSelect
      {...rest}
      placeholder={placeholder}
      searchPlaceholder="Search people"
      emptyText="No one found."
      options={options}
      value={value.map((person) => person.id)}
      onChange={(ids) => onChange(ids.flatMap((id) => byId.get(id) ?? []))}
      renderOption={(option) => {
        const person = byId.get(option.value);
        return person === undefined ? option.label : <UserCell person={person} />;
      }}
    />
  );
}
