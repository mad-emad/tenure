"use client";

import { RadioGroup as RadioGroupPrimitive } from "radix-ui";
import { cn } from "@/lib/utils";
import { focusRing } from "@/components/ui/focus";
import type { FieldControlProps } from "./field-frame";
import { type TagColor, tagBackgrounds, tagColorNames, tagColors } from "./tag-dot";

// Choosing one of the eight tag colours (10-interface.md section 5): a radio group of 24 px
// swatches, each named, the selected one ringed. A new record defaults to blue.
export function TagColorField({
  value,
  onChange,
  disabled,
  ...control
}: Partial<FieldControlProps> & {
  value: TagColor;
  onChange: (color: TagColor) => void;
  disabled?: boolean;
}) {
  return (
    <RadioGroupPrimitive.Root
      {...control}
      value={value}
      disabled={disabled}
      onValueChange={(next) => {
        const color = tagColors.find((candidate) => candidate === next);
        if (color !== undefined) {
          onChange(color);
        }
      }}
      className="flex flex-wrap gap-2"
    >
      {tagColors.map((color) => (
        <RadioGroupPrimitive.Item
          key={color}
          value={color}
          aria-label={tagColorNames[color]}
          title={tagColorNames[color]}
          className={cn(
            "size-6 rounded-full ring-offset-2 ring-offset-background data-[state=checked]:ring-2 data-[state=checked]:ring-foreground",
            tagBackgrounds[color],
            focusRing,
          )}
        />
      ))}
    </RadioGroupPrimitive.Root>
  );
}
