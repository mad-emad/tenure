// The shape of a comment thread (02-rules/announcements-and-praise.md ANN-11, ANN-14): top-level
// comments oldest first, or newest first for record comments (people.md PPL-73), each with its
// replies oldest first, one level deep.

export type ThreadComment = { id: string; parentId: string | null; createdAt: string };

export type ThreadGroup<T extends ThreadComment> = { comment: T; replies: T[] };

export type ThreadOrder = "oldestFirst" | "newestFirst";

const oldestFirst = <T extends ThreadComment>(a: T, b: T) => a.createdAt.localeCompare(b.createdAt);

/** Groups comments under their top-level comment; a reply whose parent is not loaded stands alone. */
export function threadOf<T extends ThreadComment>(
  comments: T[],
  order: ThreadOrder = "oldestFirst",
): ThreadGroup<T>[] {
  const ids = new Set(comments.map((comment) => comment.id));
  const tops = comments.filter(
    (comment) => comment.parentId === null || !ids.has(comment.parentId),
  );
  const sorted = tops.toSorted(oldestFirst);
  return (order === "newestFirst" ? sorted.toReversed() : sorted).map((comment) => ({
    comment,
    replies: comments.filter((reply) => reply.parentId === comment.id).toSorted(oldestFirst),
  }));
}

/** "Reply" on a reply answers the same top-level comment (ANN-11). */
export function replyParentOf(comment: ThreadComment): string {
  return comment.parentId ?? comment.id;
}
