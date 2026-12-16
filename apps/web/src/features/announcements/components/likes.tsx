import { useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { FeedPagination } from "@/components/shared/feed-pagination";
import { RowsSkeleton } from "@/components/shared/section-card";
import { UserCell } from "@/components/shared/user-cell";
import { ResponsiveDialog } from "@/components/ui/responsive-dialog";
import {
  useListAnnouncementLikes,
  useListAnnouncementCommentLikes,
} from "@/lib/api/generated/announcements/announcements";
import { routes } from "@/lib/routes";

const pageSize = 20;

// Who liked a post or one of its comments (ANN-13). It opens from the count beside the heart: a
// dialog from `md` and a bottom drawer on a phone, so the feed itself stays a feed.
export function LikesDialog({
  id,
  commentId,
  onClose,
}: {
  id: string;
  commentId?: string;
  onClose: () => void;
}) {
  const [page, setPage] = useState(1);
  const params = { page, pageSize };
  const post = useListAnnouncementLikes(id, params, { query: { enabled: !commentId } });
  const comment = useListAnnouncementCommentLikes(id, commentId ?? "", params, {
    query: { enabled: Boolean(commentId) },
  });
  const query = commentId ? comment : post;
  return (
    <ResponsiveDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title="Liked by"
    >
      {query.isPending ? (
        <RowsSkeleton rows={3} shape="stacked" />
      ) : query.isError ? (
        <ErrorState variant="inline" error={query.error} onRetry={() => void query.refetch()} />
      ) : (
        <>
          <ul className="flex flex-col gap-3">
            {query.data.items.map((item) => (
              <li key={item.employeeId}>
                <UserCell
                  person={{
                    displayName: item.name,
                    pictureUrl: item.pictureUrl,
                    secondary: item.jobTitle,
                  }}
                  href={routes.person(item.employeeId)}
                />
              </li>
            ))}
          </ul>
          <FeedPagination
            page={page}
            pageSize={pageSize}
            total={query.data.total}
            onPageChange={setPage}
          />
        </>
      )}
    </ResponsiveDialog>
  );
}
