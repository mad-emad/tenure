"use client";

import { MapArrowRightIcon } from "@solar-icons/react/bold/map-arrow-right";
import { zodResolver } from "@hookform/resolvers/zod";
import { useId } from "react";
import { type ControllerRenderProps, useController, useForm } from "react-hook-form";
import { z } from "zod";
import { IconButton } from "@/components/ui/icon-button";
import { Label } from "@/components/ui/label";
import { applyProblemDetails } from "@/lib/api/problem";
import { cn } from "@/lib/utils";
import { Avatar } from "./avatar";
import { FormError } from "./field";
import { MentionInput } from "./mention-input";
import type { PersonOption } from "./person-picker";
import { MoreButton } from "./section-card";
import type { UserCellPerson } from "./user-cell";

const bodySchema = z.object({
  body: z.string().trim().min(1, "Write a comment.").max(2000, "Keep it to 2,000 characters."),
});
type BodyValues = z.infer<typeof bodySchema>;

type Mentions = { people: PersonOption[]; onSearch: (query: string) => void };

// The rounded field with the send arrow inside it at the bottom end, and its error underneath.
function ComposerField({
  id,
  label,
  submitLabel,
  field,
  error,
  names,
  mentions,
  submitting,
}: {
  id: string;
  label: string;
  submitLabel: string;
  field: ControllerRenderProps<BodyValues, "body">;
  error: string | undefined;
  names: Record<string, string>;
  mentions: Mentions;
  submitting: boolean;
}) {
  const empty = field.value.trim() === "";
  return (
    <>
      <div className="relative">
        <MentionInput
          id={id}
          aria-invalid={error !== undefined}
          aria-describedby={error === undefined ? undefined : `${id}-error`}
          value={field.value}
          onChange={field.onChange}
          onBlur={field.onBlur}
          names={names}
          people={mentions.people}
          onSearch={mentions.onSearch}
          maxLength={2000}
          rows={1}
          placeholder={`${label}…`}
          compact
        />
        <IconButton
          type="submit"
          label={submitLabel}
          tooltip={false}
          aria-disabled={submitting}
          className={cn(
            "absolute end-1 bottom-1 size-8 rounded-full transition-colors duration-150 ease-out",
            empty ? "text-muted-foreground" : "text-primary",
          )}
        >
          <MapArrowRightIcon aria-hidden className="size-5 rtl:-scale-x-100" />
        </IconButton>
      </div>
      {error === undefined ? null : (
        <p id={`${id}-error`} className="ps-4 text-xs font-medium text-danger-foreground">
          {error}
        </p>
      )}
    </>
  );
}

// The box a comment, a reply or an edit is written in, as every feed has it: the writer's
// picture, then one rounded field that starts a line tall and grows as the text wraps, with the
// send arrow inside it at the bottom end. The label names the box for assistive technology and
// shows as its placeholder; an edit or a reply has a quiet Cancel under the field.
export function CommentComposer({
  label,
  submitLabel,
  initial = "",
  names,
  mentions,
  viewer,
  onSubmit,
  onCancel,
}: {
  label: string;
  submitLabel: string;
  initial?: string;
  /** The current names of the people mentioned in the text being edited. */
  names: Record<string, string>;
  /** The mention suggestions, bound by the feature to the employee search. */
  mentions: Mentions;
  /** The person writing; their picture stands before the field when the feature gives it. */
  viewer?: UserCellPerson;
  onSubmit: (body: string) => Promise<unknown>;
  onCancel?: () => void;
}) {
  const id = useId();
  const form = useForm<BodyValues>({
    resolver: zodResolver(bodySchema),
    defaultValues: { body: initial },
  });
  const { field, fieldState } = useController({ control: form.control, name: "body" });
  async function submit(values: BodyValues) {
    try {
      await onSubmit(values.body);
      form.reset({ body: "" });
      onCancel?.();
    } catch (problem) {
      applyProblemDetails(form, problem);
    }
  }
  return (
    <form
      noValidate
      className="flex min-w-0 items-start gap-3"
      onSubmit={(event) => void form.handleSubmit(submit)(event)}
    >
      {viewer === undefined ? null : (
        <Avatar
          name={viewer.displayName}
          pictureUrl={viewer.pictureUrl}
          size={32}
          decorative
          className="mt-1"
        />
      )}
      <div className="flex min-w-0 flex-1 flex-col gap-1.5">
        <Label htmlFor={id} className="sr-only">
          {label}
        </Label>
        <ComposerField
          id={id}
          label={label}
          submitLabel={submitLabel}
          field={field}
          error={fieldState.error?.message}
          names={names}
          mentions={mentions}
          submitting={form.formState.isSubmitting}
        />
        <FormError message={form.formState.errors.root?.["server"]?.message} />
        {onCancel === undefined ? null : (
          <div className="ps-4">
            <MoreButton onClick={onCancel}>Cancel</MoreButton>
          </div>
        )}
      </div>
    </form>
  );
}
