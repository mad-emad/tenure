"use client";

import type { ReactNode } from "react";
import {
  type Control,
  type ControllerRenderProps,
  type FieldPath,
  type FieldValues,
  useController,
} from "react-hook-form";
import { Checkbox } from "@/components/ui/checkbox";
import { Input } from "@/components/ui/input";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Switch } from "@/components/ui/switch";
import { Textarea } from "@/components/ui/textarea";
import { cn } from "@/lib/utils";
import { CredentialInput } from "./credential-input";
import { type FieldControlProps, FieldFrame } from "./field-frame";

/** @public */
export type FieldOption = { value: string; label: string };

type Common<T extends FieldValues, N extends FieldPath<T>> = {
  control: Control<T>;
  name: N;
  label: string;
  required?: boolean;
  hint?: ReactNode;
  disabled?: boolean;
  className?: string;
};

type Variant<T extends FieldValues, N extends FieldPath<T>> =
  | {
      variant: "text";
      type?: "text" | "email" | "password" | "tel" | "url" | "search";
      autoComplete?: string;
      placeholder?: string;
    }
  | {
      variant: "credential";
      type: "email" | "password";
      autoComplete: string;
      placeholder?: string;
    }
  | { variant: "textarea"; placeholder?: string }
  | { variant: "number"; min?: number; max?: number; step?: number }
  | { variant: "select"; options: FieldOption[]; placeholder?: string }
  | { variant: "checkbox" | "switch" }
  | { variant: "radio-group"; options: FieldOption[] }
  | {
      variant: "custom";
      render: (field: ControllerRenderProps<T, N>, control: FieldControlProps) => ReactNode;
    };

export type FieldProps<T extends FieldValues, N extends FieldPath<T>> = Common<T, N> &
  Variant<T, N>;

/** A control's text; a number that is not a number (`NaN`) shows as empty (UI-46). */
export const asText = (value: unknown): string =>
  typeof value === "string" || (typeof value === "number" && !Number.isNaN(value))
    ? String(value)
    : "";

/** What a number field stores: null for an empty or unreadable entry, never `NaN` (UI-46). */
export function numberFieldValue(input: { value: string; valueAsNumber: number }): number | null {
  return input.value === "" || Number.isNaN(input.valueAsNumber) ? null : input.valueAsNumber;
}

type ChoiceProps<T extends FieldValues, N extends FieldPath<T>> = {
  props: Common<T, N> & { options: FieldOption[]; placeholder?: string };
  field: ControllerRenderProps<T, N>;
  control: FieldControlProps;
};

function SelectControl<T extends FieldValues, N extends FieldPath<T>>({
  props,
  field,
  control,
}: ChoiceProps<T, N>) {
  return (
    <Select
      name={field.name}
      value={asText(field.value)}
      onValueChange={field.onChange}
      disabled={props.disabled}
    >
      <SelectTrigger {...control} ref={field.ref} onBlur={field.onBlur}>
        <SelectValue placeholder={props.placeholder ?? "Select"} />
      </SelectTrigger>
      <SelectContent>
        {props.options.map((option) => (
          <SelectItem key={option.value} value={option.value}>
            {option.label}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}

function RadioControl<T extends FieldValues, N extends FieldPath<T>>({
  props,
  field,
  control,
}: ChoiceProps<T, N>) {
  return (
    <RadioGroup
      {...control}
      value={asText(field.value)}
      onValueChange={field.onChange}
      disabled={props.disabled}
    >
      {props.options.map((option) => (
        <label key={option.value} className="flex items-center gap-2 text-sm">
          <RadioGroupItem value={option.value} />
          {option.label}
        </label>
      ))}
    </RadioGroup>
  );
}

function renderControl<T extends FieldValues, N extends FieldPath<T>>(
  props: FieldProps<T, N>,
  field: ControllerRenderProps<T, N>,
  control: FieldControlProps,
): ReactNode {
  const shared = {
    ...control,
    name: field.name,
    disabled: props.disabled,
    onBlur: field.onBlur,
    ref: field.ref,
  };
  switch (props.variant) {
    case "custom":
      return props.render(field, control);
    case "credential":
      return (
        <CredentialInput
          {...shared}
          label={props.label}
          type={props.type}
          autoComplete={props.autoComplete}
          placeholder={props.placeholder}
          value={asText(field.value)}
          onChange={field.onChange}
        />
      );
    case "textarea":
      return (
        <Textarea
          {...shared}
          placeholder={props.placeholder}
          value={asText(field.value)}
          onChange={field.onChange}
        />
      );
    case "number":
      return (
        <Input
          {...shared}
          type="number"
          inputMode="decimal"
          min={props.min}
          max={props.max}
          step={props.step}
          value={asText(field.value)}
          onChange={(event) => field.onChange(numberFieldValue(event.target))}
        />
      );
    case "select":
      return <SelectControl props={props} field={field} control={control} />;
    case "checkbox":
      return (
        <Checkbox
          {...shared}
          checked={field.value === true}
          onCheckedChange={(checked) => field.onChange(checked === true)}
        />
      );
    case "switch":
      return <Switch {...shared} checked={field.value === true} onCheckedChange={field.onChange} />;
    case "radio-group":
      return <RadioControl props={props} field={field} control={control} />;
    case "text":
    default:
      return (
        <Input
          {...shared}
          type={props.type ?? "text"}
          autoComplete={props.autoComplete}
          placeholder={props.placeholder}
          value={asText(field.value)}
          onChange={field.onChange}
        />
      );
  }
}

// Every form control, bound to react-hook-form (10-interface.md section 5, UI-46): the label,
// "(required)" in text, the hint and the field's error, linked to the control (A11Y-07).
export function Field<T extends FieldValues, N extends FieldPath<T>>(props: FieldProps<T, N>) {
  const { field, fieldState } = useController({ control: props.control, name: props.name });
  const inline = props.variant === "checkbox" || props.variant === "switch";
  return (
    <FieldFrame
      label={props.label}
      required={props.required}
      hint={props.hint}
      error={fieldState.error?.message}
      inline={inline}
      className={props.className}
    >
      {(control) => renderControl(props, field, control)}
    </FieldFrame>
  );
}

/** A form's own error, from a refusal that names no field (`root.server`, WEB-26). */
export function FormError({ message }: { message: string | undefined }) {
  if (message === undefined) {
    return null;
  }
  return (
    <p role="alert" className="text-sm text-danger-foreground">
      {message}
    </p>
  );
}

/**
 * A titled group of fields on a long form (UI-46): one column below `md`, two from `md`.
 * @public
 */
export function FormSection({
  title,
  description,
  children,
}: {
  title: string;
  description?: string;
  children: ReactNode;
}) {
  return (
    <section className="flex flex-col gap-4">
      <div className="flex flex-col gap-1">
        <h2 className="text-lg font-semibold">{title}</h2>
        {description === undefined ? null : (
          <p className="text-sm text-muted-foreground">{description}</p>
        )}
      </div>
      <div className={cn("grid gap-4 md:grid-cols-2")}>{children}</div>
    </section>
  );
}
