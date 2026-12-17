"use client";
import { ChatRoundLineIcon } from "@solar-icons/react/linear/chat-round-line";
import { PaperclipIcon } from "@solar-icons/react/linear/paperclip";
import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import Link from "next/link";
import { type ReactNode, useState } from "react";
import { Avatar } from "@/components/shared/avatar";
import { DateText } from "@/components/shared/format";
import { LikeButton, StepCount } from "@/components/shared/like-button";
import { MentionText } from "@/components/shared/mention-input";
import { notify } from "@/components/shared/notify";
import { MoreButton } from "@/components/shared/section-card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { linkClasses } from "@/components/ui/focus";
import { problemMessage } from "@/lib/api/problem";
import {
  useLikeAnnouncement,
  useUnlikeAnnouncement,
} from "@/lib/api/generated/announcements/announcements";
import {
  AudienceScope,
  type AnnouncementResponse,
  type ListAnnouncementsItem,
} from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";
import { useInvalidateAnnouncements } from "../hooks/use-invalidate-announcements";
import { mentionNames } from "../schemas";
import { LikesDialog } from "./likes";

type PostItem = ListAnnouncementsItem | AnnouncementResponse;

// The viewer's like shows the moment they press: the heart and the count change first, the
// request follows, and a failed request puts both back and says why.
function useLike(item: PostItem) {
  const like = useLikeAnnouncement(),
    unlike = useUnlikeAnnouncement();
  const refresh = useInvalidateAnnouncements(item.id);
  const [pressed, setPressed] = useState<boolean | null>(null);
  const liked = pressed ?? item.likedByMe;
  const count = item.likeCount + (liked === item.likedByMe ? 0 : liked ? 1 : -1);
  async function toggle() {
    if (like.isPending || unlike.isPending) return;
    setPressed(!liked);
    try {
      await (liked ? unlike : like).mutateAsync({ id: item.id });
      await refresh();
    } catch (error) {
      notify.error(problemMessage(error));
    } finally {
      setPressed(null);
    }
  }
  return { liked, count, toggle };
}

/** Who a post is for, when it is not for everyone: the first name and how many more. */
function Audience({ item }: { item: PostItem }) {
  const [first, ...rest] = item.audience;
  if (item.audienceScope === AudienceScope.everyone || first === undefined) {
    return null;
  }
  return (
    <Badge variant="secondary" className="max-w-48 self-start">
      <UsersGroupRoundedIcon aria-hidden className="size-3.5 shrink-0" />
      <span className="truncate">
        <span className="sr-only">For </span>
        {first.name}
      </span>
      {rest.length === 0 ? null : <span>+{rest.length}</span>}
    </Badge>
  );
}

/** Who posted it and when: the picture, the name, then the job title and the time under it. */
export function PostHeader({ item }: { item: PostItem }) {
  return (
    <header className="flex min-w-0 items-center gap-3">
      <Avatar name={item.authorName} pictureUrl={item.authorPictureUrl} size={40} decorative />
      <div className="flex min-w-0 flex-1 flex-col text-sm">
        <Link href={routes.person(item.authorId)} className={cn(linkClasses, "self-start")}>
          {item.authorName}
        </Link>
        <span className="text-xs text-muted-foreground">
          {item.authorJobTitle} · <DateText value={item.createdAt} show="relative" />
          {item.editedAt === null ? null : " · Edited"}
        </span>
      </div>
      <Audience item={item} />
    </header>
  );
}

// A long post shows its first lines in the feed and opens in place, so ten posts stay scannable.
const longAfter = 420;
function isLong(body: string): boolean {
  return body.length > longAfter || body.split("\n").length > 6;
}

export function PostBody({ item, clamp = false }: { item: PostItem; clamp?: boolean }) {
  const [open, setOpen] = useState(false);
  const folded = clamp && !open && isLong(item.body);
  return (
    <div className="flex flex-col gap-2">
      <div className={folded ? "line-clamp-5" : undefined}>
        <MentionText text={item.body} names={mentionNames(item.mentions)} />
      </div>
      {folded ? <MoreButton onClick={() => setOpen(true)}>Read more</MoreButton> : null}
    </div>
  );
}

// The row under a post, as every feed has it: a hairline, then the reactions at the start (the
// heart, and its count, which opens who reacted) and the speech bubble with its count at the
// end, with no words. The row reaches 10 px past the text on both sides, so the heart and the
// last count, each 10 px inside its button, stand on the text's two edges.
export function PostActions({
  item,
  comments,
  children,
}: {
  item: PostItem;
  /** What the speech bubble does here: open the thread in the feed, or go to it on the post. */
  comments: { expanded?: boolean; onPress: () => void };
  children?: ReactNode;
}) {
  const { liked, count, toggle } = useLike(item);
  const [likers, setLikers] = useState(false);
  const noun = item.commentCount === 1 ? "comment" : "comments";
  return (
    <div className="-mb-2 border-t pt-2" data-print="hide">
      <div className="-mx-2.5 flex flex-wrap items-center gap-x-2">
        <LikeButton
          liked={liked}
          count={count}
          onToggle={() => void toggle()}
          onShowLikes={() => setLikers(true)}
        />
        <div className="ms-auto flex items-center gap-x-2">
          {children}
          <Button
            variant="ghost"
            className="gap-1.5 px-2.5 text-muted-foreground"
            aria-expanded={comments.expanded}
            aria-label={
              item.commentCount === 0 ? "Comments" : `${String(item.commentCount)} ${noun}`
            }
            onClick={comments.onPress}
          >
            <ChatRoundLineIcon aria-hidden className="size-5 text-foreground" />
            {item.commentCount === 0 ? null : <StepCount value={item.commentCount} />}
          </Button>
        </div>
      </div>
      {likers ? <LikesDialog id={item.id} onClose={() => setLikers(false)} /> : null}
    </div>
  );
}

/** The files of a post in the feed: a paperclip and their count, which opens the post. */
export function FilesLink({ item }: { item: ListAnnouncementsItem }) {
  if (item.attachmentCount === 0) {
    return null;
  }
  const noun = item.attachmentCount === 1 ? "file" : "files";
  return (
    <Button variant="ghost" className="gap-1.5 px-2.5 text-muted-foreground" asChild>
      <Link
        href={routes.announcement(item.id)}
        aria-label={`${String(item.attachmentCount)} ${noun}`}
      >
        <PaperclipIcon aria-hidden className="size-5 text-foreground" />
        <span className="tabular-nums">{item.attachmentCount}</span>
      </Link>
    </Button>
  );
}
