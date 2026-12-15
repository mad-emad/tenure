"use client";

import { type Ref, useState } from "react";
import { flushSync } from "react-dom";
import type { FieldPath, FieldValues } from "react-hook-form";
import { pickerClasses } from "@/components/ui/input";
import { OptionSelect } from "@/components/ui/select";
import { cn } from "@/lib/utils";
import { Field, type FieldProps } from "./field";
import type { FieldControlProps } from "./field-frame";
import {
  fromParts,
  readTime,
  settledPart,
  stepPart,
  type TimeParts,
  toParts,
  typedPart,
} from "./time-values";

type BoundProps<T extends FieldValues, N extends FieldPath<T>> = Omit<
  Extract<FieldProps<T, N>, { variant: "custom" }>,
  "variant" | "render"
>;

const asString = (value: unknown): string => (typeof value === "string" ? value : "");

// The time field (UI-75): one field frame holding the hour and the minute as two spin buttons
// and AM or PM as a select at its end. Typing moves on by itself once a part is whole; the arrow
// keys step a part and wrap like a clock. The form holds `HH:mm` on a 24-hour clock, or null
// until the hour and the minute are both whole.

const periodOptions = [
  { value: "AM", label: "AM" },
  { value: "PM", label: "PM" },
] as const;

const segmentClasses =
  "w-6 bg-transparent text-center tabular-nums outline-none placeholder:text-muted-foreground disabled:cursor-not-allowed";

type Part = { key: "hour" | "minute"; min: number; max: number; name: string };

const hourPart: Part = { key: "hour", min: 1, max: 12, name: "hour" };
const minutePart: Part = { key: "minute", min: 0, max: 59, name: "minute" };

export function TimeControl({
  label,
  value,
  onChange,
  control,
  disabled = false,
  inputRef,
  onBlur,
}: {
  label: string;
  value: string | null;
  onChange: (value: string | null) => void;
  control?: FieldControlProps;
  disabled?: boolean;
  inputRef?: Ref<HTMLInputElement>;
  onBlur?: () => void;
}) {
  const [draft, update] = useTimeDraft(value, onChange);
  return (
    <fieldset
      aria-label={label}
      className={cn(
        pickerClasses,
        "justify-start gap-0.5 py-0 pe-0",
        "has-[input:focus-visible]:ring-2 has-[input:focus-visible]:ring-ring has-[input:focus-visible]:ring-offset-2 has-[input:focus-visible]:ring-offset-background",
        control?.["aria-invalid"] === true && "border-danger-foreground",
        disabled && "cursor-not-allowed opacity-50",
      )}
    >
      <TimeSegment
        part={hourPart}
        label={label}
        text={draft.hour}
        disabled={disabled}
        inputRef={inputRef}
        control={control}
        onText={(hour) => update({ ...draft, hour })}
        onWhole={update}
        onBlur={onBlur}
      />
      <span aria-hidden className="text-muted-foreground">
        :
      </span>
      <TimeSegment
        part={minutePart}
        label={label}
        text={draft.minute}
        disabled={disabled}
        onText={(minute) => update({ ...draft, minute })}
        onBlur={onBlur}
      />
      <OptionSelect
        quiet
        aria-label={`${label}, AM or PM`}
        options={periodOptions}
        value={draft.period}
        disabled={disabled}
        onValueChange={(period) => update({ ...draft, period: period === "PM" ? "PM" : "AM" })}
        className="-my-px ms-auto -me-px h-10 min-h-0 rounded-s-none rounded-e-md border-inherit px-3"
      />
    </fieldset>
  );
}

// The parts the person typed, kept while they are unfinished. A new value from outside (a reset,
// another field) replaces them; the value this field has just sent back does not.
function useTimeDraft(value: string | null, onChange: (value: string | null) => void) {
  const [draft, setDraft] = useState(() => toParts(value));
  const [seen, setSeen] = useState(value);
  const [ownChange, setOwnChange] = useState(false);
  if (value !== seen) {
    setSeen(value);
    if (ownChange) {
      setOwnChange(false);
    } else {
      setDraft(toParts(value));
    }
  }
  const update = (next: TimeParts) => {
    setDraft(next);
    const emitted = fromParts(next);
    if ((emitted ?? "") !== (value ?? "")) {
      setOwnChange(true);
      onChange(emitted);
    }
  };
  return [draft, update] as const;
}

// The hour (0) or the minute (1) of the same field, for moving between them by keyboard.
function partOf(input: HTMLInputElement, index: 0 | 1): HTMLInputElement | undefined {
  return input.closest("fieldset")?.querySelectorAll("input")[index];
}

// One part of the time: a two-digit spin button without a frame of its own. A whole hour moves
// on to the minute; Backspace in an empty minute goes back to the hour.
function TimeSegment({
  part,
  label,
  text,
  disabled,
  inputRef,
  control,
  onText,
  onWhole,
  onBlur,
}: {
  part: Part;
  label: string;
  text: string;
  disabled: boolean;
  inputRef?: Ref<HTMLInputElement> | undefined;
  control?: FieldControlProps | undefined;
  onText: (text: string) => void;
  /** Takes a whole time pasted into the hour, such as "9:30 pm". */
  onWhole?: (parts: TimeParts) => void;
  onBlur?: (() => void) | undefined;
}) {
  const isHour = part.key === "hour";
  return (
    <input
      ref={inputRef}
      {...control}
      role="spinbutton"
      aria-label={`${label}, ${part.name}`}
      aria-valuemin={part.min}
      aria-valuemax={part.max}
      aria-valuenow={text === "" ? undefined : Number(text)}
      aria-valuetext={text === "" ? "Empty" : text}
      inputMode="numeric"
      autoComplete="off"
      placeholder={isHour ? "hh" : "mm"}
      disabled={disabled}
      value={text}
      className={segmentClasses}
      onChange={(event) => {
        const typed = typedPart(event.target.value, part.max);
        const input = event.currentTarget;
        const whole = onWhole === undefined ? null : readTime(input.value);
        if (whole !== null) {
          onWhole?.(whole);
          return;
        }
        // The part is committed before the focus moves on, so leaving it reads what was typed.
        flushSync(() =>
          onText(typed.complete ? settledPart(typed.text, part.min, part.max) : typed.text),
        );
        if (typed.complete && isHour) {
          partOf(input, 1)?.focus();
        }
      }}
      onKeyDown={(event) => {
        if (event.key === "ArrowUp" || event.key === "ArrowDown") {
          event.preventDefault();
          onText(stepPart(text, event.key === "ArrowUp" ? 1 : -1, part.min, part.max));
        } else if (event.key === "Backspace" && text === "" && !isHour) {
          event.preventDefault();
          partOf(event.currentTarget, 0)?.focus();
        } else if (event.key === ":" && isHour) {
          event.preventDefault();
          partOf(event.currentTarget, 1)?.focus();
        }
      }}
      onFocus={(event) => event.target.select()}
      onBlur={() => {
        const settled = settledPart(text, part.min, part.max);
        if (settled !== text) {
          onText(settled);
        }
        onBlur?.();
      }}
    />
  );
}

/** A time of day, held as `HH:mm` or null: hour, minute and AM or PM. */
export function TimeField<T extends FieldValues, N extends FieldPath<T>>(props: BoundProps<T, N>) {
  return (
    <Field
      {...props}
      variant="custom"
      render={(field, control) => (
        <TimeControl
          label={props.label}
          control={control}
          inputRef={field.ref}
          disabled={props.disabled}
          value={asString(field.value) || null}
          onBlur={field.onBlur}
          onChange={field.onChange}
        />
      )}
    />
  );
}
