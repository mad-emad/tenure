"use client";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { ArrowLeftIcon } from "@solar-icons/react/linear/arrow-left";
import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { debounce, parseAsInteger, parseAsString, useQueryStates } from "nuqs";
import { useQueryClient } from "@tanstack/react-query";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { FeedPagination } from "@/components/shared/feed-pagination";
import { DateText } from "@/components/shared/format";
import { MentionText } from "@/components/shared/mention-input";
import { ErrorState } from "@/components/shared/error-state";
import { EmptyState } from "@/components/shared/empty-state";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { CardSkeleton, PageSkeleton } from "@/components/shared/skeletons";
import { notify } from "@/components/shared/notify";
import { Button } from "@/components/ui/button";
import { SearchInput } from "@/components/ui/input";
import { Card } from "@/components/ui/card";
import { HeartIcon } from "@solar-icons/react/linear/heart";
import { MegaphoneIcon } from "@solar-icons/react/linear/megaphone";
import { useSession } from "@/lib/session/session-provider";
import { routes } from "@/lib/routes";
import { problemMessage } from "@/lib/api/problem";
import {
  getListAnnouncementsQueryKey,
  useListAnnouncements,
  useGetAnnouncement,
  useDeleteAnnouncement,
  useLikeAnnouncement,
  useUnlikeAnnouncement,
} from "@/lib/api/generated/announcements/announcements";
import type { ListAnnouncementsItem, AnnouncementResponse } from "@/lib/api/generated/model";
import { linkClasses } from "@/components/ui/focus";
import { useInvalidateAnnouncements } from "../hooks/use-invalidate-announcements";
import { goneMessage, isGone } from "../gone";
import { mentionNames } from "../schemas";
import { AnnouncementForm } from "./announcement-form";
import { AnnouncementComments } from "./announcement-comments";
import { AnnouncementFiles } from "./announcement-files";
import { Likes } from "./likes";

function Post({ item }: { item: ListAnnouncementsItem | AnnouncementResponse }) {
  const like = useLikeAnnouncement(),
    unlike = useUnlikeAnnouncement();
  const refresh = useInvalidateAnnouncements(item.id);
  async function toggle() {
    try {
      await (item.likedByMe ? unlike : like).mutateAsync({ id: item.id });
      await refresh();
    } catch (error) {
      notify.error(problemMessage(error));
    }
  }
  return (
    <article className="grid min-w-0 gap-3 wrap-anywhere">
      <p className="text-sm text-muted-foreground">
        {item.authorName} · <DateText value={item.createdAt} show="dateTime" />
        {item.editedAt ? (
          <>
            {" "}
            · Edited <DateText value={item.editedAt} show="dateTime" />
          </>
        ) : null}
      </p>
      {"attachmentCount" in item ? (
        <h2 className="text-lg font-semibold">
          <Link className={linkClasses} href={routes.announcement(item.id)}>
            {item.title}
          </Link>
        </h2>
      ) : null}
      <MentionText text={item.body} names={mentionNames(item.mentions)} />
      {"attachments" in item ? (
        <AnnouncementFiles id={item.id} files={item.attachments} editable={item.can.edit} />
      ) : null}
      <div className="flex flex-wrap items-center gap-2">
        <Button
          variant="outline"
          aria-pressed={item.likedByMe}
          pending={like.isPending || unlike.isPending}
          onClick={() => void toggle()}
        >
          <HeartIcon aria-hidden className={item.likedByMe ? "fill-current" : undefined} />
          {item.likedByMe ? "Unlike" : "Like"}
        </Button>
        <Likes id={item.id} count={item.likeCount} />
        {"attachmentCount" in item ? (
          <Link className="text-sm underline" href={routes.announcement(item.id)}>
            Comments ({item.commentCount}) · Files ({item.attachmentCount})
          </Link>
        ) : null}
      </div>
    </article>
  );
}

const parsers = { q: parseAsString.withDefault(""), page: parseAsInteger.withDefault(1) };
export function AnnouncementFeed() {
  const { capabilities } = useSession();
  const [creating, setCreating] = useState(false);
  const [state, setState] = useQueryStates(parsers);
  const page = Math.max(1, state.page);
  const query = useListAnnouncements({ page, pageSize: 10, q: state.q.trim() || undefined });
  return (
    <Page>
      <PageHeader
        title="Announcements"
        actions={
          capabilities.isAdmin ? (
            <Button onClick={() => setCreating(true)}>
              <AddCircleIcon aria-hidden />
              New announcement
            </Button>
          ) : undefined
        }
      />
      <SearchInput
        className="w-full sm:w-56"
        aria-label="Search announcements"
        placeholder="Search announcements"
        value={state.q}
        onChange={(event) =>
          void setState(
            { q: event.target.value || null, page: null },
            { history: "replace", limitUrlUpdates: debounce(300) },
          )
        }
      />
      {creating ? <AnnouncementForm close={() => setCreating(false)} /> : null}
      {query.isPending ? (
        <CardSkeleton />
      ) : query.isError ? (
        <ErrorState error={query.error} onRetry={() => void query.refetch()} />
      ) : (
        <>
          {query.data.total === 0 ? (
            <EmptyState
              icon={MegaphoneIcon}
              title={state.q ? "No matching announcements." : "No announcements yet."}
            />
          ) : null}
          {query.data.items.map((item) => (
            <Card key={item.id}>
              <Post item={item} />
            </Card>
          ))}
          <FeedPagination
            page={page}
            pageSize={10}
            total={query.data.total}
            onPageChange={(next) => void setState({ page: next })}
          />
        </>
      )}
    </Page>
  );
}

export function AnnouncementDetail({ id }: { id: string }) {
  const query = useGetAnnouncement(id);
  const remove = useDeleteAnnouncement();
  const client = useQueryClient();
  const router = useRouter();
  const [editing, setEditing] = useState(false),
    [deleting, setDeleting] = useState(false);
  if (query.isPending) return <PageSkeleton />;
  if (query.isError)
    return <DetailError error={query.error} onRetry={() => void query.refetch()} />;
  const item = query.data;
  async function discard() {
    await remove.mutateAsync({ id });
    await client.invalidateQueries({ queryKey: getListAnnouncementsQueryKey() });
    router.replace(routes.announcements);
  }
  return (
    <Page>
      <PageHeader
        title={item.title}
        actions={
          <>
            {item.can.edit ? (
              <Button variant="outline" onClick={() => setEditing(true)}>
                <PenIcon aria-hidden />
                Edit
              </Button>
            ) : null}
            {item.can.delete ? (
              <Button variant="destructive" onClick={() => setDeleting(true)}>
                <TrashBinTrashIcon aria-hidden />
                Delete
              </Button>
            ) : null}
          </>
        }
      />
      <Card>
        <Post item={item} />
      </Card>
      <AnnouncementComments id={id} />
      {editing ? <AnnouncementForm record={item} close={() => setEditing(false)} /> : null}
      <ConfirmDialog
        open={deleting}
        onOpenChange={setDeleting}
        title={"Delete " + item.title + "?"}
        description="This permanently removes the announcement, its comments and files."
        confirmLabel="Delete announcement"
        destructive
        onConfirm={discard}
      />
    </Page>
  );
}

function DetailError({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  return (
    <Page>
      <PageHeader title="Announcement" />
      {isGone(error) ? (
        <Card>
          <EmptyState
            icon={MegaphoneIcon}
            title={goneMessage}
            action={
              <Button variant="outline" asChild>
                <Link href={routes.announcements}>
                  <ArrowLeftIcon aria-hidden className="rtl:rotate-180" />
                  Back to announcements
                </Link>
              </Button>
            }
          />
        </Card>
      ) : (
        <ErrorState variant="page" error={error} onRetry={onRetry} />
      )}
    </Page>
  );
}
