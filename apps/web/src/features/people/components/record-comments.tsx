"use client";

import { useState } from "react";
import { type CommentItem, Comments } from "@/components/shared/comments";
import { ErrorState } from "@/components/shared/error-state";
import { CardSkeleton } from "@/components/shared/skeletons";
import { ListEmployeesAccountKind, type RecordCommentResponse } from "@/lib/api/generated/model";
import {
  useCreateRecordComment,
  useDeleteRecordComment,
  useListEmployees,
  useListRecordComments,
  useUpdateRecordComment,
} from "@/lib/api/generated/people/people";
import { routes } from "@/lib/routes";
import { useInvalidateRecordComments } from "../hooks/use-invalidate-record-comments";
import { useSession } from "@/lib/session/session-provider";

// Comments come 20 at a time (PPL-73); "More comments" asks for a longer first page, up to the
// API's page limit of 100.
const pageSize = 20;
const maxPageSize = 100;

function toItem(comment: RecordCommentResponse): CommentItem {
  return {
    id: comment.id,
    parentId: null,
    createdAt: comment.createdAt,
    author: { displayName: comment.authorName, pictureUrl: null },
    authorHref: routes.person(comment.authorId),
    body: comment.body,
    editedAt: comment.editedAt,
    can: comment.can,
  };
}

// Admins' internal notes on a person (02-rules/people.md PPL-70 to PPL-73): newest first, 20 at a
// time, mentioning Admins only. Mounted only when its tab is open (PERF-11).
export function RecordComments({ employeeId }: { employeeId: string }) {
  const [pages, setPages] = useState(1);
  const [query, setQuery] = useState("");
  const comments = useListRecordComments({
    employeeId,
    page: 1,
    pageSize: Math.min(pageSize * pages, maxPageSize),
  });
  const admins = useListEmployees({
    accountKind: ListEmployeesAccountKind.admin,
    q: query,
    pageSize: 10,
  });
  const invalidate = useInvalidateRecordComments();
  const mutation = { mutation: { onSuccess: invalidate } };
  const create = useCreateRecordComment(mutation);
  const update = useUpdateRecordComment(mutation);
  const remove = useDeleteRecordComment(mutation);

  const { user: viewer } = useSession();

  if (comments.isPending) {
    return <CardSkeleton />;
  }
  if (comments.isError) {
    return <ErrorState error={comments.error} onRetry={() => void comments.refetch()} />;
  }
  const items = comments.data.items;
  const names = Object.fromEntries(
    items.flatMap((comment) => comment.mentions.map((person) => [person.id, person.name])),
  );

  return (
    <Comments
      viewer={viewer}
      comments={items.map(toItem)}
      names={names}
      mentions={{
        people: (admins.data?.items ?? []).map((admin) => ({
          id: admin.id,
          displayName: admin.name,
          pictureUrl: admin.pictureUrl,
          secondary: admin.jobTitle,
        })),
        onSearch: setQuery,
      }}
      canComment
      replies={false}
      order="newestFirst"
      onAdd={(body) => create.mutateAsync({ data: { employeeId, body } })}
      onEdit={(id, body) => update.mutateAsync({ id, data: { body } })}
      onDelete={(id) => remove.mutateAsync({ id })}
      more={
        comments.data.total > items.length && items.length < maxPageSize
          ? { onLoad: () => setPages((n) => n + 1), loading: comments.isFetching }
          : undefined
      }
    />
  );
}
