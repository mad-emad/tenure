"use client";

import { type ReactNode, useId } from "react";
import { Label } from "@/components/ui/label";
import { cn } from "@/lib/utils";

/** The props a field gives its control, linking it to the label, hint and error (A11Y-07). */
export type FieldControlProps = {
  id: string;
  "aria-invalid": boolean;
  "aria-describedby": string | undefined;
  "aria-required": boolean | undefined;
};

export type FieldFrameProps = {
  label: string;
  /** Marks the label "(required)" in text (UI-46). */
  required?: boolean;
  hint?: ReactNode;
  error?: string | undefined;
  /** The label sits beside the control (checkbox, switch) instead of above it. */
  inline?: boolean;
  className?: string;
  children: (control: FieldControlProps) => ReactNode;
};

// Label, optional hint and linked error around one control (10-interface.md section 5, UI-46).
// `Field` uses it for form fields; a control outside a form (the typed confirmation) uses it
// directly.
export function FieldFrame({
  label,
  required = false,
  hint,
  error,
  inline = false,
  className,
  children,
}: FieldFrameProps) {
  const id = useId();
  const hintId = hint === undefined ? undefined : `${id}-hint`;
  const errorId = error === undefined ? undefined : `${id}-error`;
  const describedBy = [hintId, errorId].filter((part) => part !== undefined).join(" ");
  const control = children({
    id,
    "aria-invalid": error !== undefined,
    "aria-describedby": describedBy === "" ? undefined : describedBy,
    "aria-required": required ? true : undefined,
  });
  const labelElement = (
    <Label htmlFor={id}>
      {label}
      {required ? <span className="font-normal text-muted-foreground">(required)</span> : null}
    </Label>
  );
  return (
    <div data-slot="field" className={cn("flex min-w-0 flex-col gap-2", className)}>
      {inline ? (
        <div className="flex items-center gap-2">
          {control}
          {labelElement}
        </div>
      ) : (
        <>
          {labelElement}
          {control}
        </>
      )}
      {hint === undefined ? null : (
        <p id={hintId} className="text-xs text-muted-foreground">
          {hint}
        </p>
      )}
      {error === undefined ? null : (
        <p id={errorId} className="text-xs font-medium text-danger-foreground">
          {error}
        </p>
      )}
    </div>
  );
}
