"use client";

import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

export type FormActionsProps = {
  submitLabel: string;
  pending: boolean;
  /** Omitted on forms with nothing to cancel back to, such as the auth card. */
  onCancel?: () => void;
  className?: string;
};

// Submit at the end edge with "Cancel" before it; stacked, submit first and full width, below
// `sm` (UI-47, UI-59). The submit is disabled while sending, so a second submit is impossible.
export function FormActions({ submitLabel, pending, onCancel, className }: FormActionsProps) {
  return (
    <div className={cn("flex flex-col-reverse gap-2 sm:flex-row sm:justify-end", className)}>
      {onCancel === undefined ? null : (
        <Button type="button" variant="outline" onClick={onCancel} disabled={pending}>
          Cancel
        </Button>
      )}
      <Button type="submit" pending={pending}>
        {submitLabel}
      </Button>
    </div>
  );
}
