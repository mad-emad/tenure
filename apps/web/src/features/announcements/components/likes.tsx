import { LikeIcon } from "@solar-icons/react/linear/like";
import { useState } from "react";
import { Button } from "@/components/ui/button";
import { ErrorState } from "@/components/shared/error-state";
import { UserCell } from "@/components/shared/user-cell";
import { FeedPagination } from "@/components/shared/feed-pagination";
import {
  useListAnnouncementLikes,
  useListAnnouncementCommentLikes,
} from "@/lib/api/generated/announcements/announcements";
import { routes } from "@/lib/routes";
export function Likes({ id, commentId, count }: { id: string; commentId?: string; count: number }) {
  const [open, setOpen] = useState(false);
  const [page, setPage] = useState(1);
  const params = { page, pageSize: 20 };
  const post = useListAnnouncementLikes(id, params, { query: { enabled: open && !commentId } });
  const comment = useListAnnouncementCommentLikes(id, commentId ?? "", params, {
    query: { enabled: open && Boolean(commentId) },
  });
  const query = commentId ? comment : post;
  if (count === 0) return null;
  return (
    <div>
      <Button variant="link" aria-expanded={open} onClick={() => setOpen(!open)}>
        <LikeIcon aria-hidden />
        {open ? "Hide likes" : "View likes (" + String(count) + ")"}
      </Button>
      {open ? (
        <div className="grid gap-2 rounded-md border p-3">
          {query.isPending ? (
            <output>Loading likes…</output>
          ) : query.isError ? (
            <ErrorState variant="inline" error={query.error} onRetry={() => void query.refetch()} />
          ) : (
            <>
              {query.data.items.map((item) => (
                <UserCell
                  key={item.employeeId}
                  person={{
                    displayName: item.name,
                    pictureUrl: item.pictureUrl,
                    secondary: item.jobTitle,
                  }}
                  href={routes.person(item.employeeId)}
                />
              ))}
              <FeedPagination
                page={page}
                pageSize={20}
                total={query.data.total}
                onPageChange={setPage}
              />
            </>
          )}
        </div>
      ) : null}
    </div>
  );
}
