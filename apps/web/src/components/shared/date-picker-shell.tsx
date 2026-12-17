"use client";

import { CalendarIcon } from "@solar-icons/react/linear/calendar";
import { EraserIcon } from "@solar-icons/react/linear/eraser";
import { type ReactNode, useState } from "react";
import { Button } from "@/components/ui/button";
import { Calendar } from "@/components/ui/calendar";
import { FieldAffordance, pickerClasses } from "@/components/ui/input";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { formatDateRange } from "@/lib/format";
import { cn } from "@/lib/utils";
import { type DateRangeValue, fromIsoDate, toIsoDate } from "./date-values";
import type { FieldControlProps } from "./field-frame";

// What every date field opens (10-interface.md section 5, UI-46): a real button that looks like
// every other field, the calendar in the glass popover and "Clear" under it, with an eraser so it
// never reads as the popover's close.

export type Limits = { min?: string; max?: string };

export function limitsFor({ min, max }: Limits) {
  const before = fromIsoDate(min);
  const after = fromIsoDate(max);
  return [
    ...(before === undefined ? [] : [{ before }]),
    ...(after === undefined ? [] : [{ after }]),
  ];
}

export const asString = (value: unknown): string => (typeof value === "string" ? value : "");

export function isRange(value: unknown): value is DateRangeValue {
  return (
    typeof value === "object" &&
    value !== null &&
    "start" in value &&
    "end" in value &&
    typeof value.start === "string" &&
    typeof value.end === "string"
  );
}

export function PickerShell({
  label,
  control,
  disabled,
  text,
  placeholder = "Pick a date",
  onClear,
  children,
}: {
  label: string;
  control: FieldControlProps;
  disabled: boolean | undefined;
  text: string | null;
  /** What the empty field reads; a filter names itself here. */
  placeholder?: string;
  onClear: (() => void) | null;
  children: (close: () => void) => ReactNode;
}) {
  const [open, setOpen] = useState(false);
  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <button type="button" {...control} disabled={disabled} className={pickerClasses}>
          <span className={cn("truncate", text === null && "text-muted-foreground")}>
            {text ?? placeholder}
          </span>
          <FieldAffordance icon={CalendarIcon} />
        </button>
      </PopoverTrigger>
      <PopoverContent>
        {children(() => setOpen(false))}
        {onClear === null ? null : (
          <Button
            variant="ghost"
            className="self-end"
            aria-label={`Clear ${label}`}
            onClick={() => {
              onClear();
              setOpen(false);
            }}
          >
            <EraserIcon aria-hidden />
            Clear
          </Button>
        )}
      </PopoverContent>
    </Popover>
  );
}

/** A start and end date in one field; it closes once both are chosen, so "from" never passes "to". */
export function DateRangeControl({
  label,
  control,
  disabled,
  placeholder,
  value,
  onChange,
  min,
  max,
}: Limits & {
  label: string;
  control: FieldControlProps;
  disabled?: boolean | undefined;
  placeholder?: string;
  value: DateRangeValue | null;
  onChange: (value: DateRangeValue | null) => void;
}) {
  return (
    <PickerShell
      label={label}
      control={control}
      disabled={disabled}
      placeholder={placeholder}
      text={value === null ? null : formatDateRange(value.start, value.end, "UTC")}
      onClear={value === null ? null : () => onChange(null)}
    >
      {(close) => (
        <Calendar
          mode="range"
          numberOfMonths={2}
          selected={{ from: fromIsoDate(value?.start), to: fromIsoDate(value?.end) }}
          defaultMonth={fromIsoDate(value?.start) ?? fromIsoDate(min)}
          disabled={limitsFor({ min, max })}
          startMonth={fromIsoDate(min)}
          endMonth={fromIsoDate(max)}
          onSelect={(range) => {
            if (range?.from === undefined) {
              onChange(null);
              return;
            }
            const start = toIsoDate(range.from);
            onChange({ start, end: range.to === undefined ? start : toIsoDate(range.to) });
            if (range.to !== undefined && range.to.getTime() !== range.from.getTime()) {
              close();
            }
          }}
        />
      )}
    </PickerShell>
  );
}
