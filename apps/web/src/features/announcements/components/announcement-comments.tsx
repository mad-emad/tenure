import { useEffect, useRef, useState } from "react";
import { Comments, type CommentItem } from "@/components/shared/comments";
import { FeedPagination } from "@/components/shared/feed-pagination";
import { ErrorState } from "@/components/shared/error-state";
import { CardSkeleton } from "@/components/shared/skeletons";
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
import { Likes } from "./likes";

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
    likes: { count: comment.likeCount, liked: comment.likedByMe },
    attachments: (
      <>
        <AnnouncementFiles
          id={id}
          commentId={comment.id}
          files={comment.attachments}
          editable={comment.can.edit}
        />
        <Likes id={id} commentId={comment.id} count={comment.likeCount} />
      </>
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
  async function toggle(commentId: string, liked: boolean) {
    if (like.isPending || unlike.isPending) return;
    try {
      await (liked ? unlike : like).mutateAsync({ id, commentId });
      await refresh(commentId);
    } catch (error) {
      notify.error(problemMessage(error));
    }
  }
  return {
    toggle,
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

export function AnnouncementComments({ id }: { id: string }) {
  const [search, setSearch] = useState("");
  const suggestions = useListAnnouncementMentionable(id, { q: search });
  const { query, setPage } = useCommentsPage(id);
  const { toggle, ...actions } = useThreadActions(id);
  if (query.isPending) return <CardSkeleton />;
  if (query.isError) return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  const entries = query.data.items.flatMap((item) => [item, ...item.replies]);
  const comments = entries.map((item) => itemFor(id, item));
  const people = (suggestions.data ?? []).map((person) => ({
    id: person.id,
    displayName: person.name,
    pictureUrl: person.pictureUrl,
    secondary: person.jobTitle,
  }));
  return (
    <section className="grid min-w-0 gap-4">
      <h2 className="font-semibold">Comments</h2>
      <Comments
        comments={comments}
        names={mentionNames(entries.flatMap((item) => item.mentions))}
        mentions={{ people, onSearch: setSearch }}
        canComment
        order="oldestFirst"
        {...actions}
        onLike={(commentId) =>
          void toggle(commentId, Boolean(entries.find((item) => item.id === commentId)?.likedByMe))
        }
      />
      <FeedPagination
        page={query.data.page}
        pageSize={pageSize}
        total={query.data.total}
        onPageChange={setPage}
      />
    </section>
  );
}
