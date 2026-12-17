"use client";

import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { ReplyIcon } from "@solar-icons/react/linear/reply";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { ChatRoundLineIcon } from "@solar-icons/react/linear/chat-round-line";
import { MenuDotsIcon } from "@solar-icons/react/linear/menu-dots";
import Link from "next/link";
import type { Route } from "next";
import { type ReactNode, useState } from "react";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { linkClasses } from "@/components/ui/focus";
import { IconButton } from "@/components/ui/icon-button";
import { formatCount } from "@/lib/format";
import { cn } from "@/lib/utils";
import { Avatar } from "./avatar";
import { CommentComposer } from "./comment-composer";
import { type ThreadComment, type ThreadOrder, replyParentOf, threadOf } from "./comment-thread";
import { ConfirmDialog } from "./confirm-dialog";
import { DateText } from "./format";
import { LikeButton } from "./like-button";
import { MentionText } from "./mention-input";
import type { PersonOption } from "./person-picker";
import type { UserCellPerson } from "./user-cell";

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
  /** The person reading; their picture stands before the box they write in. */
  viewer?: UserCellPerson;
  onAdd: (body: string, parentId: string | null) => Promise<unknown>;
  onEdit: (id: string, body: string) => Promise<unknown>;
  onDelete: (id: string) => Promise<unknown>;
  onLike?: (id: string) => void;
  /** Opens the list of people who liked a comment (ANN-13). */
  onShowLikes?: (id: string) => void;
  /** The more-comments button of a paged thread (ANN-14). */
  more?: { onLoad: () => void; loading: boolean };
  /** False for a list without replies, such as a person's record comments (PPL-70). */
  replies?: boolean;
  /** Newest first puts the composer above the list (PPL-73); oldest first, below it. */
  order?: ThreadOrder;
};

type Mode = { kind: "edit" | "reply"; id: string } | null;

// The comment's own actions behind one quiet menu, so a thread reads as words, not as buttons.
function OwnActions({
  comment,
  setMode,
  onDelete,
}: {
  comment: CommentItem;
  setMode: (mode: Mode) => void;
  onDelete: (comment: CommentItem) => void;
}) {
  if (!comment.can.edit && !comment.can.delete) {
    return null;
  }
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <IconButton label="Comment actions" tooltip={false}>
          <MenuDotsIcon aria-hidden />
        </IconButton>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start">
        {comment.can.edit ? (
          <DropdownMenuItem onSelect={() => setMode({ kind: "edit", id: comment.id })}>
            <PenIcon aria-hidden />
            Edit
          </DropdownMenuItem>
        ) : null}
        {comment.can.delete ? (
          <DropdownMenuItem destructive onSelect={() => onDelete(comment)}>
            <TrashBinTrashIcon aria-hidden />
            Delete
          </DropdownMenuItem>
        ) : null}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

// One comment: the picture, then the name with the time beside it, the words, and one row of
// quiet icons under them (like, reply, the author's own actions). The row starts 10 px before
// the words, so its first icon, 20 px inside a 40 px button, stands on the words' edge.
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
  const { likes } = comment;
  const { onLike, onShowLikes } = props;
  return (
    <article id={`comment-${comment.id}`} className="flex min-w-0 scroll-mt-20 gap-3">
      <Avatar
        name={comment.author.displayName}
        pictureUrl={comment.author.pictureUrl}
        size={32}
        decorative
      />
      <div className="flex min-w-0 flex-1 flex-col gap-1">
        <div className="flex min-w-0 flex-wrap items-baseline gap-x-2 text-sm">
          {comment.authorHref === undefined ? (
            <span className="font-medium">{comment.author.displayName}</span>
          ) : (
            <Link href={comment.authorHref} className={linkClasses}>
              {comment.author.displayName}
            </Link>
          )}
          <span className="text-xs text-muted-foreground">
            <DateText value={comment.createdAt} show="relative" />
            {comment.editedAt === null ? null : " · Edited"}
            {likes === undefined || likes.count === 0 || onShowLikes === undefined ? null : (
              <>
                {" · "}
                <button
                  type="button"
                  aria-label={`${formatCount(likes.count, "like", "likes")}. Show who liked it`}
                  className={cn(linkClasses, "text-xs font-normal text-muted-foreground")}
                  onClick={() => onShowLikes(comment.id)}
                >
                  {formatCount(likes.count, "like", "likes")}
                </button>
              </>
            )}
          </span>
        </div>
        <MentionText text={comment.body} names={props.names} />
        {comment.attachments}
        <div className="-ms-2.5 flex flex-wrap items-center" data-print="hide">
          {likes === undefined || onLike === undefined ? null : (
            <LikeButton
              liked={likes.liked}
              count={likes.count}
              onToggle={() => onLike(comment.id)}
            />
          )}
          {props.canComment && props.replies !== false ? (
            <IconButton
              label="Reply"
              onClick={() => setMode({ kind: "reply", id: replyParentOf(comment) })}
            >
              <ReplyIcon aria-hidden className="size-5 rtl:-scale-x-100" />
            </IconButton>
          ) : null}
          <OwnActions comment={comment} setMode={setMode} onDelete={onDelete} />
        </div>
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
      <CommentComposer
        label="Edit comment"
        submitLabel="Save"
        initial={comment.body}
        names={all.names}
        mentions={all.mentions}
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
    <CommentComposer
      label="Add a comment"
      submitLabel="Comment"
      names={props.names}
      mentions={props.mentions}
      viewer={props.viewer}
      onSubmit={(body) => props.onAdd(body, null)}
    />
  ) : null;
  return (
    <section aria-label="Comments" className="flex flex-col gap-4">
      {order === "newestFirst" ? composer : null}
      <ul className="flex flex-col gap-4">
        {threadOf(props.comments, order).map(({ comment, replies }) => (
          <li key={comment.id} className="flex flex-col gap-2">
            {entry(comment)}
            {replies.length === 0 && !(mode?.kind === "reply" && mode.id === comment.id) ? null : (
              <ul className="ms-4 flex flex-col gap-2 border-s ps-6">
                {replies.map((reply) => (
                  <li key={reply.id}>{entry(reply)}</li>
                ))}
                {mode?.kind === "reply" && mode.id === comment.id ? (
                  <li>
                    <CommentComposer
                      label={`Reply to ${comment.author.displayName}`}
                      submitLabel="Reply"
                      names={props.names}
                      mentions={props.mentions}
                      viewer={props.viewer}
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
