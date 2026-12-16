"use client";
import { ArrowLeftIcon } from "@solar-icons/react/linear/arrow-left";
import { MegaphoneIcon } from "@solar-icons/react/linear/megaphone";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { CardNote, RowList, SectionCard, rowClasses } from "@/components/shared/section-card";
import { PageSkeleton } from "@/components/shared/skeletons";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import {
  getListAnnouncementsQueryKey,
  useDeleteAnnouncement,
  useGetAnnouncement,
} from "@/lib/api/generated/announcements/announcements";
import { AudienceScope, type AnnouncementResponse } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { goneMessage, isGone } from "../gone";
import { AnnouncementComments } from "./announcement-comments";
import { AnnouncementFiles } from "./announcement-files";
import { AnnouncementForm } from "./announcement-form";
import { PostActions, PostBody, PostHeader } from "./post";

const scopeNouns = {
  [AudienceScope.everyone]: "Everyone",
  [AudienceScope.company]: "Companies",
  [AudienceScope.department]: "Departments",
  [AudienceScope.employees]: "People",
};

/** The facts of a post beside it: when it was posted and edited, and who it is for. */
function PostFacts({ item }: { item: AnnouncementResponse }) {
  const everyone = item.audienceScope === AudienceScope.everyone;
  return (
    <SectionCard title="About this post" icon={MegaphoneIcon}>
      <RowList as="dl">
        <div className={rowClasses}>
          <dt className="text-muted-foreground">Posted</dt>
          <dd className="text-end">
            <DateText value={item.createdAt} show="dateTime" />
          </dd>
        </div>
        {item.editedAt === null ? null : (
          <div className={rowClasses}>
            <dt className="text-muted-foreground">Edited</dt>
            <dd className="text-end">
              <DateText value={item.editedAt} show="dateTime" />
            </dd>
          </div>
        )}
        <div className={rowClasses}>
          <dt className="text-muted-foreground">
            {everyone ? "For" : scopeNouns[item.audienceScope]}
          </dt>
          <dd className="min-w-0 text-end wrap-anywhere">
            {everyone ? "Everyone" : item.audience.map((member) => member.name).join(", ")}
          </dd>
        </div>
      </RowList>
    </SectionCard>
  );
}

const commentsAnchor = "comments";

function DetailBody({ item }: { item: AnnouncementResponse }) {
  return (
    <div className="grid grid-cols-1 gap-4 xl:grid-cols-3">
      <div className="flex min-w-0 flex-col gap-4 xl:col-span-2">
        <Card className="wrap-anywhere">
          <PostHeader item={item} />
          <PostBody item={item} />
          {item.attachments.length > 0 || item.can.edit ? (
            <AnnouncementFiles id={item.id} files={item.attachments} editable={item.can.edit} />
          ) : null}
          <PostActions
            item={item}
            comments={{
              onPress: () =>
                document.getElementById(commentsAnchor)?.scrollIntoView({ block: "start" }),
            }}
          />
        </Card>
        <div id={commentsAnchor} className="grid scroll-mt-20">
          <SectionCard
            title="Comments"
            action={item.commentCount === 0 ? undefined : <CardNote>{item.commentCount}</CardNote>}
          >
            <AnnouncementComments id={item.id} />
          </SectionCard>
        </div>
      </div>
      <aside className="min-w-0">
        <PostFacts item={item} />
      </aside>
    </div>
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
      <DetailBody item={item} />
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
