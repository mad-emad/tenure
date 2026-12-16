"use client";

import { CloseIcon } from "@solar-icons/react/linear/close";
import { MapArrowRightIcon } from "@solar-icons/react/linear/map-arrow-right";
import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { Button } from "@/components/ui/button";
import { applyProblemDetails } from "@/lib/api/problem";
import { Field, FormError } from "./field";
import { MentionInput } from "./mention-input";
import type { PersonOption } from "./person-picker";

const bodySchema = z.object({
  body: z.string().trim().min(1, "Write a comment.").max(2000, "Keep it to 2,000 characters."),
});
type BodyValues = z.infer<typeof bodySchema>;

// The box a comment, a reply or an edit is written in: its visible label, the text with
// mentions, and its buttons. The box starts one line tall and grows with the text; from `sm` the
// buttons sit at its end, on its line.
export function CommentComposer({
  label,
  submitLabel,
  initial = "",
  names,
  mentions,
  onSubmit,
  onCancel,
}: {
  label: string;
  submitLabel: string;
  initial?: string;
  /** The current names of the people mentioned in the text being edited. */
  names: Record<string, string>;
  /** The mention suggestions, bound by the feature to the employee search. */
  mentions: { people: PersonOption[]; onSearch: (query: string) => void };
  onSubmit: (body: string) => Promise<unknown>;
  onCancel?: () => void;
}) {
  const form = useForm<BodyValues>({
    resolver: zodResolver(bodySchema),
    defaultValues: { body: initial },
  });
  async function submit(values: BodyValues) {
    try {
      await onSubmit(values.body);
      form.reset({ body: "" });
      onCancel?.();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }
  return (
    <form
      noValidate
      className="flex flex-col gap-2"
      onSubmit={(event) => void form.handleSubmit(submit)(event)}
    >
      <div className="flex flex-col gap-2 sm:flex-row sm:items-end">
        <div className="min-w-0 flex-1">
          <Field
            variant="custom"
            control={form.control}
            name="body"
            label={label}
            render={(field, control) => (
              <MentionInput
                {...control}
                value={field.value}
                onChange={field.onChange}
                onBlur={field.onBlur}
                names={names}
                people={mentions.people}
                onSearch={mentions.onSearch}
                maxLength={2000}
                rows={1}
                compact
              />
            )}
          />
        </div>
        <div className="flex justify-end gap-2">
          {onCancel === undefined ? null : (
            <Button variant="ghost" onClick={onCancel}>
              <CloseIcon aria-hidden />
              Cancel
            </Button>
          )}
          <Button type="submit" pending={form.formState.isSubmitting}>
            <MapArrowRightIcon aria-hidden className="rtl:rotate-180" />
            {submitLabel}
          </Button>
        </div>
      </div>
      <FormError message={form.formState.errors.root?.["server"]?.message} />
    </form>
  );
}
