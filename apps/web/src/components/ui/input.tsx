import type { Icon } from "@solar-icons/react/lib/types";
import { MagnifierIcon } from "@solar-icons/react/linear/magnifier";
import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { focusRing } from "./focus";

// The one field language (10-interface.md UI-73): 40 px tall, full width, `rounded-md`,
// the grey `input` outline on the page colour, 12 px in, `text-sm`. Disabled fields dim, invalid
// fields take the danger outline; focus is the shared ring. Typed fields that are read-only sit
// on `muted` (`typedClasses`; a button is never "read-only", so pickers leave it out).
const controlClasses = cn(
  "w-full min-w-0 rounded-md border border-input bg-background px-3 text-sm placeholder:text-muted-foreground",
  "transition-colors duration-150 ease-out disabled:cursor-not-allowed disabled:opacity-50",
  "aria-invalid:border-danger-foreground",
  focusRing,
);

/** A field the person types into: the control plus the read-only fill. */
export const typedClasses = cn(controlClasses, "read-only:bg-muted");

/** A field that opens a picker: the value at the start, the affordance icon at the end. */
export const pickerClasses = cn(
  controlClasses,
  "flex min-h-10 items-center justify-between gap-2 py-1.5 text-start",
);

// The icon at the end of every picker field (select, combobox, person, date, time): 16 px in
// `muted-foreground`, 12 px from the end edge, the same place in every field (UI-73).
export function FieldAffordance({
  icon: Glyph,
  className,
  ...props
}: { icon: Icon } & ComponentProps<"svg">) {
  return (
    <Glyph
      aria-hidden
      className={cn("pointer-events-none size-4 shrink-0 text-muted-foreground", className)}
      {...props}
    />
  );
}

export function Input({ className, type = "text", ...props }: ComponentProps<"input">) {
  return (
    <input
      type={type}
      data-slot="input"
      className={cn(typedClasses, "h-10", type === "number" && "tabular-nums", className)}
      {...props}
    />
  );
}

// The search field, the one field with a leading icon besides the credential fields (UI-73):
// the magnifier 12 px in, the words after it.
export function SearchInput({ className, ...props }: Omit<ComponentProps<"input">, "type">) {
  return (
    <span className={cn("relative flex", className)}>
      <FieldAffordance icon={MagnifierIcon} className="absolute start-3 top-3" />
      <Input type="search" className="ps-9" {...props} />
    </span>
  );
}
