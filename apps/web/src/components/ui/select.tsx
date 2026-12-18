"use client";

import { AltArrowDownIcon } from "@solar-icons/react/linear/alt-arrow-down";
import { CheckIcon } from "@solar-icons/react/linear/check";
import { Select as SelectPrimitive } from "radix-ui";
import type { ComponentProps, ReactNode } from "react";
import { cn } from "@/lib/utils";
import { FieldAffordance, pickerClasses } from "./input";
import { glassItem, glassSurface, overlayMotion } from "./surface";

const Select = SelectPrimitive.Root;
const SelectValue = SelectPrimitive.Value;

function SelectTrigger({
  className,
  children,
  ...props
}: ComponentProps<typeof SelectPrimitive.Trigger>) {
  return (
    <SelectPrimitive.Trigger
      data-slot="select-trigger"
      className={cn(
        pickerClasses,
        "h-10 data-[placeholder]:text-muted-foreground [&>span]:truncate",
        className,
      )}
      {...props}
    >
      {children}
      <SelectPrimitive.Icon asChild>
        <FieldAffordance icon={AltArrowDownIcon} />
      </SelectPrimitive.Icon>
    </SelectPrimitive.Trigger>
  );
}

function SelectContent({
  className,
  children,
  position = "popper",
  ...props
}: ComponentProps<typeof SelectPrimitive.Content>) {
  return (
    <SelectPrimitive.Portal>
      <SelectPrimitive.Content
        data-slot="select-content"
        position={position}
        className={cn(
          glassSurface,
          "relative z-50 max-h-(--radix-select-content-available-height) min-w-(--radix-select-trigger-width) overflow-hidden",
          "origin-(--radix-select-content-transform-origin)",
          overlayMotion,
          position === "popper" &&
            "data-[side=bottom]:translate-y-1 data-[side=top]:-translate-y-1",
          className,
        )}
        {...props}
      >
        <SelectPrimitive.Viewport>{children}</SelectPrimitive.Viewport>
      </SelectPrimitive.Content>
    </SelectPrimitive.Portal>
  );
}

function SelectItem({
  className,
  children,
  ...props
}: ComponentProps<typeof SelectPrimitive.Item>) {
  return (
    <SelectPrimitive.Item
      data-slot="select-item"
      className={cn(glassItem, "w-full pe-8", className)}
      {...props}
    >
      <span className="absolute end-2 flex size-4 items-center justify-center">
        <SelectPrimitive.ItemIndicator>
          <CheckIcon aria-hidden className="size-4" />
        </SelectPrimitive.ItemIndicator>
      </span>
      <SelectPrimitive.ItemText>{children}</SelectPrimitive.ItemText>
    </SelectPrimitive.Item>
  );
}

/** An option; `icon` is a small mark drawn before the label, in the list and in the trigger. */
export type SelectOption = { value: string; label: string; icon?: ReactNode };

/**
 * A select of plain options, the one way to write one: `Field variant="select"`, the table
 * filters and every inline choice use it. The rest of its props go to the trigger (id, ARIA
 * links, ref, blur), so a field frame can label it.
 */
export function OptionSelect({
  options,
  value,
  onValueChange,
  placeholder = "Select",
  name,
  disabled,
  inline = false,
  quiet = false,
  className,
  ...trigger
}: Omit<ComponentProps<typeof SelectTrigger>, "children" | "onChange" | "value"> & {
  options: readonly SelectOption[];
  value: string;
  onValueChange: (value: string) => void;
  placeholder?: string;
  /**
   * The one exception to full width (UI-73): a choice inside a row of text, such as a day's half
   * in a leave request or the rows per page, is as wide as its longest option.
   */
  inline?: boolean;
  /**
   * Without the field's outline and fill, for a choice inside another control, such as the month
   * and year of the calendar or the half of the day in the time field.
   */
  quiet?: boolean;
}) {
  return (
    <Select name={name} value={value} onValueChange={onValueChange} disabled={disabled}>
      <SelectTrigger
        {...trigger}
        className={cn(
          (inline || quiet) && "w-fit",
          quiet && "gap-1 border-transparent bg-transparent px-2 font-medium hover:bg-accent",
          className,
        )}
      >
        <SelectValue placeholder={placeholder} />
      </SelectTrigger>
      <SelectContent>
        {options.map((option) => (
          <SelectItem key={option.value} value={option.value}>
            {option.icon ? (
              <span className="flex min-w-0 items-center gap-2">
                {option.icon}
                <span className="truncate">{option.label}</span>
              </span>
            ) : (
              option.label
            )}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
