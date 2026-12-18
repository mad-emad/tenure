"use client";
import { HandStarsIcon } from "@solar-icons/react/linear/hand-stars";
import { MedalRibbonIcon } from "@solar-icons/react/linear/medal-ribbon";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import Link from "next/link";
import { useState } from "react";
import { Avatar } from "@/components/shared/avatar";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { FeedPagination } from "@/components/shared/feed-pagination";
import { DateText } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { CardSkeleton } from "@/components/shared/skeletons";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { linkClasses } from "@/components/ui/focus";
import { IconButton } from "@/components/ui/icon-button";
import type { PraiseBadge, PraiseItem } from "@/lib/api/generated/model";
import { useDeletePraise, useListPraise } from "@/lib/api/generated/praise/praise";
import { problemMessage } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";
import { praiseBadges } from "../badges";
import { useInvalidatePraise } from "../hooks/use-invalidate-praise";
import { BadgeMedal } from "./badge-medal";

const pageSize = 10;

export function PraiseFeed({
  recipientId,
  badge,
  q,
  page,
  onPageChange,
  onClearFilters,
  onGivePraise,
}: {
  recipientId?: string;
  badge?: PraiseBadge;
  q?: string;
  page: number;
  onPageChange: (page: number) => void;
  onClearFilters?: () => void;
  onGivePraise?: () => void;
}) {
  const [deleting, setDeleting] = useState<PraiseItem | null>(null);

  const query = useListPraise({
    page,
    pageSize,
    recipientId,
    badge,
    q: q?.trim() || undefined,
  });

  if (query.isPending) {
    return (
      <div className="grid gap-4">
        <CardSkeleton />
        <CardSkeleton />
      </div>
    );
  }

  if (query.isError) {
    return <ErrorState error={query.error} onRetry={() => void query.refetch()} />;
  }

  const { items, total } = query.data;
  const narrowed = Boolean(q?.trim() || badge);
  if (items.length === 0 && page === 1) {
    return (
      <EmptyPraise
        narrowed={narrowed}
        onClearFilters={onClearFilters}
        onGivePraise={onGivePraise}
      />
    );
  }

  return (
    <div className="flex flex-col gap-4">
      <ul className="flex flex-col gap-4">
        {items.map((item) => {
          return <PraiseRow key={item.id} item={item} onRemove={setDeleting} />;
        })}
      </ul>

      <FeedPagination total={total} page={page} pageSize={pageSize} onPageChange={onPageChange} />

      {deleting ? <RemovePraise item={deleting} close={() => setDeleting(null)} /> : null}
    </div>
  );
}

// One praise, read the way it is said out loud: who is praised and for what, the words, and who
// said them. The badge's medal leads, so a page of praise can be scanned by colour.
function PraiseRow({ item, onRemove }: { item: PraiseItem; onRemove: (item: PraiseItem) => void }) {
  return (
    <li>
      <Card>
        <div className="flex min-w-0 items-center gap-3">
          <BadgeMedal badge={item.badge} />
          <div className="flex min-w-0 flex-1 flex-col text-sm">
            {/* The remove button sits on the name's own line, as far from the card's top as from
                its end. */}
            <div className="flex min-w-0 items-center gap-2">
              <Link href={routes.person(item.recipientId)} className={cn(linkClasses, "min-w-0")}>
                {item.recipientName}
              </Link>
              {item.can.delete ? (
                <IconButton
                  label={`Remove praise for ${item.recipientName}`}
                  className="-my-1.5 ms-auto -me-1 size-8 shrink-0"
                  onClick={() => {
                    onRemove(item);
                  }}
                >
                  <TrashBinTrashIcon aria-hidden />
                </IconButton>
              ) : null}
            </div>
            <span className="text-xs text-muted-foreground">
              {praiseBadges[item.badge].label} · {item.recipientJobTitle}
            </span>
          </div>
        </div>
        <p className="rounded-lg bg-background p-4 text-sm break-words whitespace-pre-wrap">
          {item.message}
        </p>
        <div className="flex min-w-0 items-center gap-2 text-xs text-muted-foreground">
          <Avatar name={item.giverName} pictureUrl={item.giverPictureUrl} size={24} decorative />
          <span className="min-w-0">
            From{" "}
            <Link href={routes.person(item.giverId)} className={cn(linkClasses, "text-foreground")}>
              {item.giverName}
            </Link>{" "}
            · <DateText value={item.createdAt} show="relative" />
          </span>
        </div>
      </Card>
    </li>
  );
}
function RemovePraise({ item, close }: { item: PraiseItem; close: () => void }) {
  const remove = useDeletePraise();
  const invalidate = useInvalidatePraise();
  return (
    <ConfirmDialog
      open
      onOpenChange={(open) => {
        if (!open) {
          remove.reset();
          close();
        }
      }}
      title="Remove this praise?"
      description="It will disappear from the praise feed and the recipient's profile. This cannot be undone."
      confirmLabel="Remove praise"
      destructive
      pending={remove.isPending}
      error={remove.isError ? problemMessage(remove.error) : undefined}
      onConfirm={async () => {
        await remove.mutateAsync({ id: item.id });
        await invalidate(item.id);
        notify.success("Praise removed.");
      }}
    />
  );
}

function EmptyPraise({
  narrowed,
  onClearFilters,
  onGivePraise,
}: {
  narrowed: boolean;
  onClearFilters: (() => void) | undefined;
  onGivePraise: (() => void) | undefined;
}) {
  return (
    <Card>
      <EmptyState
        variant={narrowed ? "no-results" : "no-data"}
        icon={MedalRibbonIcon}
        title={narrowed ? "No praise matches those filters." : "No praise yet."}
        onClearFilters={narrowed ? onClearFilters : undefined}
        action={
          !narrowed && onGivePraise ? (
            <Button type="button" onClick={onGivePraise}>
              <HandStarsIcon aria-hidden />
              Give praise
            </Button>
          ) : undefined
        }
      />
    </Card>
  );
}
