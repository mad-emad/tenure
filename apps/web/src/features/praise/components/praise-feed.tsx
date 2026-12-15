"use client";
import { HandStarsIcon } from "@solar-icons/react/linear/hand-stars";
import { FeedPagination } from "@/components/shared/feed-pagination";

import { ArrowRightIcon } from "@solar-icons/react/linear/arrow-right";
import { MedalRibbonIcon } from "@solar-icons/react/linear/medal-ribbon";
import { TrashBinMinimalisticIcon } from "@solar-icons/react/linear/trash-bin-minimalistic";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { CardSkeleton } from "@/components/shared/skeletons";
import { UserCell } from "@/components/shared/user-cell";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { IconButton } from "@/components/ui/icon-button";
import type { PraiseBadge, PraiseItem } from "@/lib/api/generated/model";
import { useDeletePraise, useListPraise } from "@/lib/api/generated/praise/praise";
import { problemMessage } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { praiseBadges } from "../badges";
import { useInvalidatePraise } from "../hooks/use-invalidate-praise";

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

function PraiseRow({ item, onRemove }: { item: PraiseItem; onRemove: (item: PraiseItem) => void }) {
  const meta = praiseBadges[item.badge];
  const Icon = meta.icon;
  return (
    <li key={item.id}>
      <Card>
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div className="flex flex-wrap items-center gap-2">
            <UserCell
              person={{
                displayName: item.giverName,
                pictureUrl: item.giverPictureUrl,
                secondary: item.giverJobTitle,
              }}
              href={routes.person(item.giverId)}
              size="sm"
            />
            <ArrowRightIcon
              aria-hidden
              className="size-4 shrink-0 text-muted-foreground rtl:rotate-180"
            />
            <UserCell
              person={{
                displayName: item.recipientName,
                pictureUrl: item.recipientPictureUrl,
                secondary: item.recipientJobTitle,
              }}
              href={routes.person(item.recipientId)}
              size="sm"
            />
          </div>
          <div className="flex items-center gap-2">
            <Badge variant="secondary" className="gap-1.5">
              <Icon aria-hidden className="size-3.5" />
              {meta.label}
            </Badge>
            {item.can.delete ? (
              <IconButton
                label={`Remove praise for ${item.recipientName}`}
                variant="ghost"
                onClick={() => {
                  onRemove(item);
                }}
              >
                <TrashBinMinimalisticIcon aria-hidden />
              </IconButton>
            ) : null}
          </div>
        </div>
        <p className="text-sm break-words whitespace-pre-wrap">{item.message}</p>
        <span className="text-xs text-muted-foreground">
          <DateText value={item.createdAt} show="relative" />
        </span>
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
