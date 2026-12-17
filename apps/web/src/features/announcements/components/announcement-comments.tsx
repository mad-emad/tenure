import { useEffect, useRef, useState } from "react";
import { Comments, type CommentItem } from "@/components/shared/comments";
import { FeedPagination } from "@/components/shared/feed-pagination";
import { ErrorState } from "@/components/shared/error-state";
import { RowsSkeleton } from "@/components/shared/section-card";
import { notify } from "@/components/shared/notify";
import { problemMessage } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import {
  useListAnnouncementMentionable,
  useListAnnouncementComments,
  useCreateAnnouncementComment,
  useUpdateAnnouncementComment,
  useDeleteAnnouncementComment,
  useLikeAnnouncementComment,
  useUnlikeAnnouncementComment,
} from "@/lib/api/generated/announcements/announcements";
import type {
  AnnouncementCommentResponse,
  AnnouncementCommentReply,
} from "@/lib/api/generated/model";
import { useCommentTarget } from "../hooks/use-comment-target";
import { useInvalidateAnnouncements } from "../hooks/use-invalidate-announcements";
import { mentionNames } from "../schemas";
import { AnnouncementFiles } from "./announcement-files";
import { LikesDialog } from "./likes";
import { useSession } from "@/lib/session/session-provider";

function itemFor(
  id: string,
  comment: AnnouncementCommentResponse | AnnouncementCommentReply,
): CommentItem {
  return {
    id: comment.id,
    parentId: comment.parentCommentId,
    createdAt: comment.createdAt,
    editedAt: comment.editedAt,
    body: comment.body,
    author: {
      displayName: comment.authorName,
      pictureUrl: comment.authorPictureUrl,
      secondary: comment.authorJobTitle,
    },
    authorHref: routes.person(comment.authorId),
    can: comment.can,
    attachments:
      comment.attachments.length === 0 && !comment.can.edit ? undefined : (
        <AnnouncementFiles
          id={id}
          commentId={comment.id}
          files={comment.attachments}
          editable={comment.can.edit}
        />
      ),
  };
}
function useThreadActions(id: string) {
  const refresh = useInvalidateAnnouncements(id);
  const create = useCreateAnnouncementComment(),
    update = useUpdateAnnouncementComment(),
    remove = useDeleteAnnouncementComment();
  const like = useLikeAnnouncementComment(),
    unlike = useUnlikeAnnouncementComment();
  // The viewer's press shows at once: the comment it is on and what it turned the like into,
  // until the thread has been read again (or the press failed and the heart goes back).
  const [pressed, setPressed] = useState<{ commentId: string; liked: boolean } | null>(null);
  async function toggle(commentId: string, liked: boolean) {
    if (like.isPending || unlike.isPending) return;
    setPressed({ commentId, liked: !liked });
    try {
      await (liked ? unlike : like).mutateAsync({ id, commentId });
      await refresh(commentId);
    } catch (error) {
      notify.error(problemMessage(error));
    } finally {
      setPressed(null);
    }
  }
  return {
    toggle,
    pressed,
    onAdd: async (body: string, parentCommentId: string | null) => {
      await create.mutateAsync({ id, data: { body, parentCommentId } });
      await refresh();
    },
    onEdit: async (commentId: string, body: string) => {
      await update.mutateAsync({ id, commentId, data: { body } });
      await refresh(commentId);
    },
    onDelete: async (commentId: string) => {
      await remove.mutateAsync({ id, commentId });
      await refresh(commentId);
    },
  };
}
const pageSize = 20;

// Scrolls once to the comment a mention points at, as soon as its page has rendered.
function useScrollToComment(target: string | null, loaded: unknown) {
  const done = useRef<string | null>(null);
  useEffect(() => {
    if (target === null || done.current === target || loaded === undefined) return;
    const element = document.getElementById(`comment-${target}`);
    if (element === null) return;
    done.current = target;
    element.scrollIntoView({ block: "start" });
  }, [target, loaded]);
}

// A mention link (`#comment-<id>`) first loads the page that holds the comment; after that the
// pager moves freely until the link changes.
function useCommentsPage(id: string) {
  const target = useCommentTarget();
  const [chosen, setChosen] = useState<{ target: string | null; page: number } | null>(null);
  const page = chosen?.target === target ? chosen.page : null;
  const query = useListAnnouncementComments(
    id,
    page === null && target !== null
      ? { commentId: target, pageSize }
      : { page: page ?? 1, pageSize },
  );
  useScrollToComment(target, query.data);
  return { query, setPage: (next: number) => setChosen({ target, page: next }) };
}

/** The like of a comment as the viewer sees it: the API's, with their own press on top. */
function likesOf(
  comment: AnnouncementCommentResponse | AnnouncementCommentReply,
  pressed: { commentId: string; liked: boolean } | null,
) {
  if (pressed === null || pressed.commentId !== comment.id || pressed.liked === comment.likedByMe) {
    return { count: comment.likeCount, liked: comment.likedByMe };
  }
  return { count: comment.likeCount + (pressed.liked ? 1 : -1), liked: pressed.liked };
}

// The thread of one post (ANN-10 to ANN-14): comments oldest first with one level of replies,
// the composer under them, and the pager. It has no frame of its own: the feed opens it inside
// the post's card or in a drawer, and the post's page puts it in a card.
export function AnnouncementComments({ id }: { id: string }) {
  const [search, setSearch] = useState("");
  const [likers, setLikers] = useState<string | null>(null);
  const suggestions = useListAnnouncementMentionable(id, { q: search });
  const { query, setPage } = useCommentsPage(id);
  const { toggle, pressed, ...actions } = useThreadActions(id);
  const { user: viewer } = useSession();
  if (query.isPending) return <RowsSkeleton rows={2} shape="stacked" />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  const entries = query.data.items.flatMap((item) => [item, ...item.replies]);
  const comments = entries.map((item) => ({
    ...itemFor(id, item),
    likes: likesOf(item, pressed),
  }));
  const people = (suggestions.data ?? []).map((person) => ({
    id: person.id,
    displayName: person.name,
    pictureUrl: person.pictureUrl,
    secondary: person.jobTitle,
  }));
  return (
    <div className="flex min-w-0 flex-col gap-4">
      <Comments
        viewer={viewer}
        comments={comments}
        names={mentionNames(entries.flatMap((item) => item.mentions))}
        mentions={{ people, onSearch: setSearch }}
        canComment
        order="oldestFirst"
        {...actions}
        onLike={(commentId) =>
          void toggle(commentId, Boolean(entries.find((item) => item.id === commentId)?.likedByMe))
        }
        onShowLikes={setLikers}
      />
      <FeedPagination
        page={query.data.page}
        pageSize={pageSize}
        total={query.data.total}
        onPageChange={setPage}
      />
      {likers === null ? null : (
        <LikesDialog id={id} commentId={likers} onClose={() => setLikers(null)} />
      )}
    </div>
  );
}
