"use client";

import { CalendarIcon } from "lucide-react";
import { type ReactNode, useState } from "react";
import type { FieldPath, FieldValues } from "react-hook-form";
import { Button } from "@/components/ui/button";
import { Calendar } from "@/components/ui/calendar";
import { Input } from "@/components/ui/input";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { formatDate, formatDateRange } from "@/lib/format";
import {
  type DateRangeValue,
  fromIsoDate,
  joinDateTime,
  splitDateTime,
  toIsoDate,
} from "./date-values";
import { Field, type FieldProps } from "./field";
import type { FieldControlProps } from "./field-frame";

// The one set of date and time fields (10-interface.md section 5): the calendar in a popover
// opened by a real button, a native time input, "Clear" beside the trigger, weeks from Monday.

type BoundProps<T extends FieldValues, N extends FieldPath<T>> = Omit<
  Extract<FieldProps<T, N>, { variant: "custom" }>,
  "variant" | "render"
>;

type Limits = { min?: string; max?: string };

function limitsFor({ min, max }: Limits) {
  const before = fromIsoDate(min);
  const after = fromIsoDate(max);
  return [
    ...(before === undefined ? [] : [{ before }]),
    ...(after === undefined ? [] : [{ after }]),
  ];
}

const asString = (value: unknown): string => (typeof value === "string" ? value : "");

function isRange(value: unknown): value is DateRangeValue {
  return (
    typeof value === "object" &&
    value !== null &&
    "start" in value &&
    "end" in value &&
    typeof value.start === "string" &&
    typeof value.end === "string"
  );
}

function PickerShell({
  label,
  control,
  disabled,
  text,
  onClear,
  children,
}: {
  label: string;
  control: FieldControlProps;
  disabled: boolean | undefined;
  text: string | null;
  onClear: (() => void) | null;
  children: (close: () => void) => ReactNode;
}) {
  const [open, setOpen] = useState(false);
  return (
    <div className="flex items-center gap-2">
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger asChild>
          <Button
            variant="outline"
            {...control}
            disabled={disabled}
            className="min-w-0 flex-1 justify-start font-normal"
          >
            <CalendarIcon aria-hidden className="text-muted-foreground" />
            {text === null ? <span className="text-muted-foreground">Pick a date</span> : text}
          </Button>
        </PopoverTrigger>
        <PopoverContent align="start" className="w-auto p-0">
          {children(() => setOpen(false))}
        </PopoverContent>
      </Popover>
      {onClear === null ? null : (
        <Button variant="ghost" aria-label={`Clear ${label}`} disabled={disabled} onClick={onClear}>
          Clear
        </Button>
      )}
    </div>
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
      render={(field, control) => {
        const value = asString(field.value);
        return (
          <PickerShell
            label={props.label}
            control={control}
            disabled={props.disabled}
            text={value === "" ? null : formatDate(value, "UTC")}
            onClear={value === "" ? null : () => field.onChange(null)}
          >
            {(close) => (
              <Calendar
                mode="single"
                selected={fromIsoDate(value)}
                defaultMonth={fromIsoDate(value) ?? fromIsoDate(min)}
                disabled={limitsFor({ min, max })}
                onSelect={(date) => {
                  field.onChange(date === undefined ? null : toIsoDate(date));
                  close();
                }}
              />
            )}
          </PickerShell>
        );
      }}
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
        const value = isRange(raw) ? raw : null;
        return (
          <PickerShell
            label={props.label}
            control={control}
            disabled={props.disabled}
            text={value === null ? null : formatDateRange(value.start, value.end, "UTC")}
            onClear={value === null ? null : () => field.onChange(null)}
          >
            {(close) => (
              <Calendar
                mode="range"
                numberOfMonths={2}
                selected={{ from: fromIsoDate(value?.start), to: fromIsoDate(value?.end) }}
                defaultMonth={fromIsoDate(value?.start) ?? fromIsoDate(min)}
                disabled={limitsFor({ min, max })}
                onSelect={(range) => {
                  if (range?.from === undefined) {
                    field.onChange(null);
                    return;
                  }
                  const start = toIsoDate(range.from);
                  field.onChange({
                    start,
                    end: range.to === undefined ? start : toIsoDate(range.to),
                  });
                  if (range.to !== undefined && range.to.getTime() !== range.from.getTime()) {
                    close();
                  }
                }}
              />
            )}
          </PickerShell>
        );
      }}
    />
  );
}

/** A time of day, held as `HH:mm` or null, in the native time input. */
export function TimeField<T extends FieldValues, N extends FieldPath<T>>(props: BoundProps<T, N>) {
  return (
    <Field
      {...props}
      variant="custom"
      render={(field, control) => (
        <Input
          {...control}
          type="time"
          name={field.name}
          ref={field.ref}
          disabled={props.disabled}
          value={asString(field.value)}
          onBlur={field.onBlur}
          onChange={(event) =>
            field.onChange(event.target.value === "" ? null : event.target.value)
          }
          className="w-36"
        />
      )}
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
          <div className="flex flex-wrap items-center gap-2">
            <div className="min-w-0 flex-1">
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
                    onSelect={(picked) => {
                      field.onChange(
                        picked === undefined ? null : joinDateTime(toIsoDate(picked), time),
                      );
                      close();
                    }}
                  />
                )}
              </PickerShell>
            </div>
            <Input
              type="time"
              aria-label={`${props.label}, time`}
              disabled={props.disabled === true || date === ""}
              value={time}
              onChange={(event) => field.onChange(joinDateTime(date, event.target.value))}
              className="w-36"
            />
          </div>
        );
      }}
    />
  );
}
