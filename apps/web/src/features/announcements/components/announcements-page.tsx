"use client";
import { AddIcon } from "@solar-icons/react/linear/add";
import { MegaphoneIcon } from "@solar-icons/react/linear/megaphone";
import Link from "next/link";
import { useState } from "react";
import { debounce, parseAsInteger, parseAsString, useQueryStates } from "nuqs";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { FeedPagination } from "@/components/shared/feed-pagination";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RowList, SectionCard, rowClasses } from "@/components/shared/section-card";
import { CardSkeleton } from "@/components/shared/skeletons";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { linkClasses } from "@/components/ui/focus";
import { SearchInput } from "@/components/ui/input";
import { Sheet, SheetBody, SheetContent, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import { useIsMobile } from "@/components/ui/use-is-mobile";
import { useListAnnouncements } from "@/lib/api/generated/announcements/announcements";
import type { ListAnnouncementsItem } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { cn } from "@/lib/utils";
import { AnnouncementComments } from "./announcement-comments";
import { AnnouncementForm } from "./announcement-form";
import { FilesLink, PostActions, PostBody, PostHeader } from "./post";

// The thread of a post in the feed: inside the post's card from `md`, where there is room to
// read on, and in a bottom drawer on a phone, so the feed keeps its place behind it.
function FeedThread({ id, onClose }: { id: string; onClose: () => void }) {
  const phone = useIsMobile();
  if (phone) {
    return (
      <Sheet
        open
        onOpenChange={(open) => {
          if (!open) onClose();
        }}
      >
        <SheetContent side="bottom" aria-describedby={undefined}>
          <SheetHeader>
            <SheetTitle>Comments</SheetTitle>
          </SheetHeader>
          <SheetBody>
            <AnnouncementComments id={id} />
          </SheetBody>
        </SheetContent>
      </Sheet>
    );
  }
  return (
    <div className="border-t pt-4 duration-200 ease-out motion-safe:animate-in motion-safe:fade-in-0 motion-safe:slide-in-from-top-1">
      <AnnouncementComments id={id} />
    </div>
  );
}

const postAnchor = (id: string) => `announcement-${id}`;

function FeedPost({ item }: { item: ListAnnouncementsItem }) {
  const [thread, setThread] = useState(false);
  return (
    <article id={postAnchor(item.id)} className="min-w-0 scroll-mt-20 wrap-anywhere">
      <Card>
        <PostHeader item={item} />
        <div className="flex flex-col gap-2">
          <h2 className="text-lg font-semibold">
            <Link className={linkClasses} href={routes.announcement(item.id)}>
              {item.title}
            </Link>
          </h2>
          <PostBody item={item} clamp />
        </div>
        <PostActions item={item} comments={{ expanded: thread, onPress: () => setThread(!thread) }}>
          <FilesLink item={item} />
        </PostActions>
        {thread ? <FeedThread id={item.id} onClose={() => setThread(false)} /> : null}
      </Card>
    </article>
  );
}

// The rail beside the feed from `xl`: the headlines of the posts on this page, so ten posts
// can be scanned in one look and any of them reached in one press.
function Headlines({ items }: { items: ListAnnouncementsItem[] }) {
  return (
    <SectionCard title="On this page" icon={MegaphoneIcon} className="sticky top-8">
      <RowList>
        {items.map((item) => (
          <li key={item.id} className={cn(rowClasses, "flex-col items-stretch gap-0")}>
            <a
              href={`#${postAnchor(item.id)}`}
              className={cn(linkClasses, "line-clamp-2 self-start wrap-anywhere")}
            >
              {item.title}
            </a>
            <span className="text-xs text-muted-foreground">
              {item.authorName} · <DateText value={item.createdAt} show="relative" />
            </span>
          </li>
        ))}
      </RowList>
    </SectionCard>
  );
}

const pageSize = 10;
const parsers = { q: parseAsString.withDefault(""), page: parseAsInteger.withDefault(1) };
export function AnnouncementFeed() {
  const { capabilities } = useSession();
  const [creating, setCreating] = useState(false);
  const [state, setState] = useQueryStates(parsers);
  const page = Math.max(1, state.page);
  const query = useListAnnouncements({ page, pageSize, q: state.q.trim() || undefined });
  const items = query.data?.items ?? [];
  return (
    <Page>
      <PageHeader
        title="Announcements"
        actions={
          capabilities.isAdmin ? (
            <Button onClick={() => setCreating(true)}>
              <AddIcon aria-hidden />
              New announcement
            </Button>
          ) : undefined
        }
      />
      <div className="grid grid-cols-1 gap-4 xl:grid-cols-3">
        <div className="flex min-w-0 flex-col gap-4 xl:col-span-2">
          <SearchInput
            className="w-full sm:w-72"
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
          {query.isPending ? (
            <CardSkeleton />
          ) : query.isError ? (
            <ErrorState error={query.error} onRetry={() => void query.refetch()} />
          ) : (
            <>
              {query.data.total === 0 ? (
                <Card>
                  <EmptyState
                    icon={MegaphoneIcon}
                    title={state.q ? "No matching announcements." : "No announcements yet."}
                  />
                </Card>
              ) : null}
              {items.map((item) => (
                <FeedPost key={item.id} item={item} />
              ))}
              <FeedPagination
                page={page}
                pageSize={pageSize}
                total={query.data.total}
                onPageChange={(next) => void setState({ page: next })}
              />
            </>
          )}
        </div>
        {items.length > 1 ? (
          <aside className="hidden min-w-0 xl:block">
            <Headlines items={items} />
          </aside>
        ) : null}
      </div>
      {creating ? <AnnouncementForm close={() => setCreating(false)} /> : null}
    </Page>
  );
}
