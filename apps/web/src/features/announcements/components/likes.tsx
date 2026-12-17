import { useState } from "react";
import { Avatar } from "@/components/shared/avatar";
import { ErrorState } from "@/components/shared/error-state";
import { FeedPagination } from "@/components/shared/feed-pagination";
import { RowsSkeleton } from "@/components/shared/section-card";
import { UserCell } from "@/components/shared/user-cell";
import { focusRing } from "@/components/ui/focus";
import { ResponsiveDialog } from "@/components/ui/responsive-dialog";
import {
  useListAnnouncementLikes,
  useListAnnouncementCommentLikes,
} from "@/lib/api/generated/announcements/announcements";
import { formatCount } from "@/lib/format";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";

const pageSize = 20;

const faces = 3;

/** "Amara and 8 others" for nine likes whose first is Amara Okafor; the whole name when alone. */
export function likedByWords(firstName: string, count: number): string {
  const [given = firstName] = firstName.split(" ");
  return count <= 1 ? firstName : `${given} and ${formatCount(count - 1, "other", "others")}`;
}

// Who liked a post, said at the end of its row (ANN-13): up to three faces and, from `sm`, "Liked
// by Amara and 8 others". It opens the whole list; the heart and its count only like.
export function LikedBy({ id, count, onOpen }: { id: string; count: number; onOpen: () => void }) {
  const query = useListAnnouncementLikes(
    id,
    { page: 1, pageSize: faces },
    { query: { enabled: count > 0 } },
  );
  const people = query.data?.items ?? [];
  const [first] = people;
  if (count === 0 || first === undefined) {
    return null;
  }
  const words = `Liked by ${likedByWords(first.name, count)}`;
  return (
    <button
      type="button"
      aria-label={`${words}. Show who liked it`}
      onClick={onOpen}
      className={cn(
        focusRing,
        "flex h-10 min-w-0 items-center gap-2 rounded-md px-2.5 text-sm text-muted-foreground transition-colors duration-150 ease-out hover:text-foreground",
      )}
    >
      <span className="flex shrink-0">
        {people.map((person, index) => (
          <Avatar
            key={person.employeeId}
            name={person.name}
            pictureUrl={person.pictureUrl}
            size={24}
            decorative
            className={cn("ring-2 ring-card", index > 0 && "-ms-1.5")}
          />
        ))}
      </span>
      <span className="truncate max-sm:sr-only">{words}</span>
    </button>
  );
}

// Who liked a post or one of its comments (ANN-13). It opens from the words that say who liked
// it: a dialog from `md` and a bottom drawer on a phone, so the feed itself stays a feed.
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
