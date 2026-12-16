"use client";

import type { ReactNode } from "react";
import type { FieldValues, SubmitHandler, UseFormReturn } from "react-hook-form";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Sheet,
  SheetBody,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { FormError } from "./field";
import { FormActions } from "./form-actions";

export type FormContainerProps<TIn extends FieldValues, TOut> = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  description?: string;
  form: UseFormReturn<TIn, unknown, TOut>;
  /** Saves; it maps a refusal with `applyProblemDetails`, notifies and closes on success (WEB-26, WEB-27). */
  onSubmit: SubmitHandler<TOut>;
  submitLabel: string;
  children: ReactNode;
};

// The form inside a dialog or sheet: fields, the form's own error and the actions. The submit is
// disabled while saving, and the container cannot be dismissed meanwhile (UI-47).
function FormBody<TIn extends FieldValues, TOut>({
  form,
  onSubmit,
  submitLabel,
  onCancel,
  children,
}: Pick<FormContainerProps<TIn, TOut>, "form" | "onSubmit" | "submitLabel" | "children"> & {
  onCancel: () => void;
}) {
  const { isSubmitting, errors } = form.formState;
  return (
    <form
      noValidate
      className="flex flex-col gap-4"
      onSubmit={(event) => void form.handleSubmit(onSubmit)(event)}
    >
      <div className="flex flex-col gap-4">{children}</div>
      <FormError message={errors.root?.["server"]?.message} />
      <FormActions submitLabel={submitLabel} pending={isSubmitting} onCancel={onCancel} />
    </form>
  );
}

/** A short form, about six fields or fewer, in a dialog (10-interface.md UI-45). */
export function FormDialog<TIn extends FieldValues, TOut>(
  props: FormContainerProps<TIn, TOut> & { size?: "sm" | "default" },
) {
  const submitting = props.form.formState.isSubmitting;
  const change = (open: boolean) => {
    if (!submitting) {
      props.onOpenChange(open);
    }
  };
  return (
    <Dialog open={props.open} onOpenChange={change}>
      <DialogContent size={props.size ?? "default"}>
        <DialogHeader>
          <DialogTitle>{props.title}</DialogTitle>
          {props.description === undefined ? null : (
            <DialogDescription>{props.description}</DialogDescription>
          )}
        </DialogHeader>
        <FormBody {...props} onCancel={() => change(false)} />
      </DialogContent>
    </Dialog>
  );
}

/**
 * A short form that edits one row while the list stays visible (UI-45); a bottom drawer below
 * `sm`, like every dialog on a phone.
 * @public
 */
export function FormSheet<TIn extends FieldValues, TOut>(props: FormContainerProps<TIn, TOut>) {
  const submitting = props.form.formState.isSubmitting;
  const change = (open: boolean) => {
    if (!submitting) {
      props.onOpenChange(open);
    }
  };
  return (
    <Sheet open={props.open} onOpenChange={change}>
      <SheetContent side="end">
        <SheetHeader>
          <SheetTitle>{props.title}</SheetTitle>
          {props.description === undefined ? null : (
            <SheetDescription>{props.description}</SheetDescription>
          )}
        </SheetHeader>
        <SheetBody>
          <FormBody {...props} onCancel={() => change(false)} />
        </SheetBody>
      </SheetContent>
    </Sheet>
  );
}
