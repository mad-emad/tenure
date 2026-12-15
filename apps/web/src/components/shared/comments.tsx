"use client";

import { SendSquareIcon } from "@solar-icons/react/linear/send-square";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { ReplyIcon } from "@solar-icons/react/linear/reply";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { CloseCircleIcon } from "@solar-icons/react/linear/close-circle";
import { ChatRoundLineIcon } from "@solar-icons/react/linear/chat-round-line";
import { zodResolver } from "@hookform/resolvers/zod";
import { HeartIcon } from "@solar-icons/react/linear/heart";
import type { Route } from "next";
import { type ReactNode, useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { Button } from "@/components/ui/button";
import { applyProblemDetails } from "@/lib/api/problem";
import { cn } from "@/lib/utils";
import { type ThreadComment, type ThreadOrder, replyParentOf, threadOf } from "./comment-thread";
import { ConfirmDialog } from "./confirm-dialog";
import { Field, FormError } from "./field";
import { DateText } from "./format";
import { MentionInput, MentionText } from "./mention-input";
import type { PersonOption } from "./person-picker";
import { UserCell, type UserCellPerson } from "./user-cell";

export type CommentItem = ThreadComment & {
  author: UserCellPerson;
  authorHref?: Route;
  /** Stored text with mention tokens (X-81, X-83). */
  body: string;
  editedAt: string | null;
  /** What the API says the viewer may do (API-25). */
  can: { edit: boolean; delete: boolean };
  /** Announcement comments only (ANN-13). */
  likes?: { count: number; liked: boolean };
  /** The comment's files, rendered by the owning feature. */
  attachments?: ReactNode;
};

export type CommentsProps = {
  comments: CommentItem[];
  /** The current names of the people mentioned in the loaded comments. */
  names: Record<string, string>;
  /** The mention suggestions, bound by the feature to the employee search. */
  mentions: { people: PersonOption[]; onSearch: (query: string) => void };
  canComment: boolean;
  onAdd: (body: string, parentId: string | null) => Promise<unknown>;
  onEdit: (id: string, body: string) => Promise<unknown>;
  onDelete: (id: string) => Promise<unknown>;
  onLike?: (id: string) => void;
  /** The more-comments button of a paged thread (ANN-14). */
  more?: { onLoad: () => void; loading: boolean };
  /** False for a list without replies, such as a person's record comments (PPL-70). */
  replies?: boolean;
  /** Newest first puts the composer above the list (PPL-73); oldest first, below it. */
  order?: ThreadOrder;
};

const bodySchema = z.object({
  body: z.string().trim().min(1, "Write a comment.").max(2000, "Keep it to 2,000 characters."),
});
type BodyValues = z.infer<typeof bodySchema>;

function Composer({
  label,
  submitLabel,
  initial = "",
  props,
  onSubmit,
  onCancel,
}: {
  label: string;
  submitLabel: string;
  initial?: string;
  props: CommentsProps;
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
            names={props.names}
            people={props.mentions.people}
            onSearch={props.mentions.onSearch}
            maxLength={2000}
            rows={2}
          />
        )}
      />
      <FormError message={form.formState.errors.root?.["server"]?.message} />
      <div className="flex justify-end gap-2">
        {onCancel === undefined ? null : (
          <Button variant="ghost" onClick={onCancel}>
            <CloseCircleIcon aria-hidden />
            Cancel
          </Button>
        )}
        <Button type="submit" pending={form.formState.isSubmitting}>
          <SendSquareIcon aria-hidden />
          {submitLabel}
        </Button>
      </div>
    </form>
  );
}

type Mode = { kind: "edit" | "reply"; id: string } | null;

function CommentView({
  comment,
  props,
  setMode,
  onDelete,
}: {
  comment: CommentItem;
  props: CommentsProps;
  setMode: (mode: Mode) => void;
  onDelete: (comment: CommentItem) => void;
}) {
  return (
    <article id={`comment-${comment.id}`} className="flex scroll-mt-20 flex-col gap-1">
      <div className="flex flex-wrap items-center gap-2">
        <UserCell person={comment.author} href={comment.authorHref} size="sm" />
        <span className="text-xs text-muted-foreground">
          <DateText value={comment.createdAt} show="relative" />
          {comment.editedAt === null ? null : " · Edited"}
        </span>
      </div>
      <MentionText text={comment.body} names={props.names} />
      {comment.attachments}
      <div className="-ms-2 flex flex-wrap items-center gap-1" data-print="hide">
        {comment.likes === undefined || props.onLike === undefined ? null : (
          <Button
            variant="ghost"
            aria-pressed={comment.likes.liked}
            onClick={() => props.onLike?.(comment.id)}
          >
            <HeartIcon
              aria-hidden
              className={cn(comment.likes.liked && "fill-current text-primary")}
            />
            Like
            <span className="tabular-nums">{comment.likes.count}</span>
          </Button>
        )}
        {props.canComment && props.replies !== false ? (
          <Button
            variant="ghost"
            onClick={() => setMode({ kind: "reply", id: replyParentOf(comment) })}
          >
            <ReplyIcon aria-hidden />
            Reply
          </Button>
        ) : null}
        {comment.can.edit ? (
          <Button variant="ghost" onClick={() => setMode({ kind: "edit", id: comment.id })}>
            <PenIcon aria-hidden />
            Edit
          </Button>
        ) : null}
        {comment.can.delete ? (
          <Button variant="ghost" onClick={() => onDelete(comment)}>
            <TrashBinTrashIcon aria-hidden />
            Delete
          </Button>
        ) : null}
      </div>
    </article>
  );
}

function Entry(props: {
  comment: CommentItem;
  all: CommentsProps;
  mode: Mode;
  setMode: (mode: Mode) => void;
  onDelete: (comment: CommentItem) => void;
}) {
  const { comment, all, mode, setMode } = props;
  if (mode?.kind === "edit" && mode.id === comment.id) {
    return (
      <Composer
        label="Edit comment"
        submitLabel="Save"
        initial={comment.body}
        props={all}
        onSubmit={(body) => all.onEdit(comment.id, body)}
        onCancel={() => setMode(null)}
      />
    );
  }
  return <CommentView comment={comment} props={all} setMode={setMode} onDelete={props.onDelete} />;
}

// One comment thread for announcements, companies and profiles (10-interface.md section 5):
// comments with one level of replies, edit and delete as the API's flags allow, and mentions.
export function Comments(props: CommentsProps) {
  const [mode, setMode] = useState<Mode>(null);
  const [deleting, setDeleting] = useState<CommentItem | null>(null);
  const entry = (comment: CommentItem) => (
    <Entry comment={comment} all={props} mode={mode} setMode={setMode} onDelete={setDeleting} />
  );
  const order = props.order ?? "oldestFirst";
  const composer = props.canComment ? (
    <Composer
      label="Add a comment"
      submitLabel="Comment"
      props={props}
      onSubmit={(body) => props.onAdd(body, null)}
    />
  ) : null;
  return (
    <section aria-label="Comments" className="flex flex-col gap-4">
      {order === "newestFirst" ? composer : null}
      <ul className="flex flex-col gap-4">
        {threadOf(props.comments, order).map(({ comment, replies }) => (
          <li key={comment.id} className="flex flex-col gap-3">
            {entry(comment)}
            {replies.length === 0 && !(mode?.kind === "reply" && mode.id === comment.id) ? null : (
              <ul className="ms-4 flex flex-col gap-3 border-s ps-4">
                {replies.map((reply) => (
                  <li key={reply.id}>{entry(reply)}</li>
                ))}
                {mode?.kind === "reply" && mode.id === comment.id ? (
                  <li>
                    <Composer
                      label={`Reply to ${comment.author.displayName}`}
                      submitLabel="Reply"
                      props={props}
                      onSubmit={(body) => props.onAdd(body, comment.id)}
                      onCancel={() => setMode(null)}
                    />
                  </li>
                ) : null}
              </ul>
            )}
          </li>
        ))}
      </ul>
      {props.more === undefined ? null : (
        <Button
          variant="outline"
          className="self-start"
          pending={props.more.loading}
          onClick={props.more.onLoad}
        >
          <ChatRoundLineIcon aria-hidden />
          Show more comments
        </Button>
      )}
      {order === "oldestFirst" ? composer : null}
      {deleting === null ? null : (
        <ConfirmDialog
          open
          onOpenChange={(open) => (open ? undefined : setDeleting(null))}
          title="Delete this comment?"
          description={
            deleting.parentId === null
              ? "Its replies are deleted too. This cannot be undone."
              : "This cannot be undone."
          }
          confirmLabel="Delete comment"
          destructive
          onConfirm={() => props.onDelete(deleting.id)}
        />
      )}
    </section>
  );
}
