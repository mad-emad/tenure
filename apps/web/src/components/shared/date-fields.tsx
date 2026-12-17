"use client";

import type { FieldPath, FieldValues } from "react-hook-form";
import { Calendar } from "@/components/ui/calendar";
import { formatDate } from "@/lib/format";
import {
  asString,
  DateRangeControl,
  isRange,
  type Limits,
  limitsFor,
  PickerShell,
} from "./date-picker-shell";
import { fromIsoDate, joinDateTime, splitDateTime, toIsoDate } from "./date-values";
import { Field, type FieldProps } from "./field";
import type { FieldControlProps } from "./field-frame";
import { TimeControl } from "./time-field";

// The one set of date and time fields (10-interface.md section 5, UI-46): each looks like every
// other field (40 px, full width) with its affordance icon at the end, a calendar for a date and
// a clock for a time. The calendar opens in the glass popover from a real button, with "Clear"
// under it; weeks start on Monday.

type BoundProps<T extends FieldValues, N extends FieldPath<T>> = Omit<
  Extract<FieldProps<T, N>, { variant: "custom" }>,
  "variant" | "render"
>;

type DatePickerProps = Limits & {
  label: string;
  placeholder?: string;
  value: string | null;
  onChange: (value: string | null) => void;
  disabled?: boolean;
};

function DatePickerControl({
  label,
  placeholder,
  value,
  onChange,
  control,
  disabled,
  min,
  max,
}: DatePickerProps & { control: FieldControlProps }) {
  const selected = fromIsoDate(value ?? undefined);
  return (
    <PickerShell
      label={label}
      control={control}
      disabled={disabled}
      placeholder={placeholder}
      text={selected && value ? formatDate(value, "UTC") : null}
      onClear={selected ? () => onChange(null) : null}
    >
      {(close) => (
        <Calendar
          mode="single"
          selected={selected}
          defaultMonth={selected ?? fromIsoDate(min)}
          disabled={limitsFor({ min, max })}
          startMonth={fromIsoDate(min)}
          endMonth={fromIsoDate(max)}
          onSelect={(date) => {
            onChange(date === undefined ? null : toIsoDate(date));
            close();
          }}
        />
      )}
    </PickerShell>
  );
}

/** A calendar date, held as `YYYY-MM-DD` or null. */
export function DateField<T extends FieldValues, N extends FieldPath<T>>({
  min,
  max,
  ...props
}: BoundProps<T, N> & Limits) {
  return (
    <Field
      {...props}
      variant="custom"
      render={(field, control) => (
        <DatePickerControl
          label={props.label}
          control={control}
          disabled={props.disabled}
          min={min}
          max={max}
          value={asString(field.value) || null}
          onChange={field.onChange}
        />
      )}
    />
  );
}

/** A start and end date, held as `{ start, end }` or null; it closes once both are chosen. */
export function DateRangeField<T extends FieldValues, N extends FieldPath<T>>({
  min,
  max,
  ...props
}: BoundProps<T, N> & Limits) {
  return (
    <Field
      {...props}
      variant="custom"
      render={(field, control) => {
        const raw: unknown = field.value;
        return (
          <DateRangeControl
            label={props.label}
            control={control}
            disabled={props.disabled}
            min={min}
            max={max}
            value={isRange(raw) ? raw : null}
            onChange={field.onChange}
          />
        );
      }}
    />
  );
}

/** A local date and time, held as `YYYY-MM-DDTHH:mm` or null: the calendar and a time input. */
export function DateTimeField<T extends FieldValues, N extends FieldPath<T>>({
  min,
  max,
  ...props
}: BoundProps<T, N> & Limits) {
  return (
    <Field
      {...props}
      variant="custom"
      render={(field, control) => {
        const { date, time } = splitDateTime(asString(field.value));
        return (
          <div className="grid gap-2 sm:grid-cols-2">
            <PickerShell
              label={props.label}
              control={control}
              disabled={props.disabled}
              text={date === "" ? null : formatDate(date, "UTC")}
              onClear={date === "" ? null : () => field.onChange(null)}
            >
              {(close) => (
                <Calendar
                  mode="single"
                  selected={fromIsoDate(date)}
                  defaultMonth={fromIsoDate(date) ?? fromIsoDate(min)}
                  disabled={limitsFor({ min, max })}
                  startMonth={fromIsoDate(min)}
                  endMonth={fromIsoDate(max)}
                  onSelect={(picked) => {
                    field.onChange(
                      picked === undefined ? null : joinDateTime(toIsoDate(picked), time),
                    );
                    close();
                  }}
                />
              )}
            </PickerShell>
            <TimeControl
              label={`${props.label}, time`}
              disabled={props.disabled === true || date === ""}
              value={time === "" ? null : time}
              onChange={(next) => field.onChange(joinDateTime(date, next ?? ""))}
            />
          </div>
        );
      }}
    />
  );
}
