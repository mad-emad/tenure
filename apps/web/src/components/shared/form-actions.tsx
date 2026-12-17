"use client";

import { CloseIcon } from "@solar-icons/react/linear/close";
import { ActionIcon, actionWord } from "./action-icon";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

export type FormActionsProps = {
  submitLabel: string;
  pending: boolean;
  /** Omitted on forms with nothing to cancel back to, such as the auth card. */
  onCancel?: () => void;
  className?: string;
};

/** The two buttons of a form or a dialog share one least width, so neither dwarfs the other. */
export const actionWidth = "sm:min-w-24";

// Submit at the end edge with "Cancel" before it; stacked, submit first and full width, below
// `sm` (UI-47, UI-59). The submit shows its verb alone, as short as "Cancel", and is disabled
// while sending, so a second submit is impossible.
export function FormActions({ submitLabel, pending, onCancel, className }: FormActionsProps) {
  return (
    <div className={cn("flex flex-col-reverse gap-2 sm:flex-row sm:justify-end", className)}>
      {onCancel === undefined ? null : (
        <Button
          type="button"
          variant="outline"
          className={actionWidth}
          onClick={onCancel}
          disabled={pending}
        >
          <CloseIcon aria-hidden />
          Cancel
        </Button>
      )}
      <Button type="submit" className={actionWidth} aria-label={submitLabel} pending={pending}>
        <ActionIcon label={submitLabel} />
        {actionWord(submitLabel)}
      </Button>
    </div>
  );
}
