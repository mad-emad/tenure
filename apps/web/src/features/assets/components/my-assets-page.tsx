"use client";

import { GalleryIcon } from "@solar-icons/react/linear/gallery";
import { LaptopMinimalisticIcon } from "@solar-icons/react/linear/laptop-minimalistic";
import type { UseQueryResult } from "@tanstack/react-query";
import { useState } from "react";
import { DataTableFooter } from "@/components/shared/data-table/data-table-footer";
import { DataToolbar } from "@/components/shared/data-table/data-toolbar";
import { type TableState, useTableState } from "@/components/shared/data-table/use-table-state";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { tagTints } from "@/components/shared/tag-dot";
import { Card } from "@/components/ui/card";
import { focusRing, linkClasses } from "@/components/ui/focus";
import { ResponsiveDialog } from "@/components/ui/responsive-dialog";
import { Skeleton } from "@/components/ui/skeleton";
import { useListMyAssets } from "@/lib/api/generated/assets/assets";
import type { ListMyAssetsItem, PagedResponseOfListMyAssetsItem } from "@/lib/api/generated/model";
import { formatCount } from "@/lib/format";
import { cn } from "@/lib/utils";
import { assetConditionLabels } from "../labels";
import { AssetTypeIcon } from "./asset-type-icon";

const grid = "grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3";

/** A search box earns its place only once the assets no longer fit one screen. */
const searchFrom = 9;

function AssetPhotos({ asset, onClose }: { asset: ListMyAssetsItem; onClose: () => void }) {
  return (
    <ResponsiveDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={asset.name}
      description={`${asset.tag} · ${asset.typeName}`}
    >
      <ul className="flex flex-col gap-4">
        {asset.photos.map((photo) => (
          <li key={photo.id} className="flex flex-col gap-2">
            <img
              src={photo.url}
              alt={`${asset.name}, ${photo.fileName}`}
              width={640}
              height={480}
              className="h-auto w-full rounded-lg object-cover"
            />
            <a href={photo.url} download className={cn(linkClasses, "self-start text-sm")}>
              {photo.fileName}
            </a>
          </li>
        ))}
      </ul>
    </ResponsiveDialog>
  );
}

// The top of an asset's card: its first photo, which opens the rest, or, with no photo, the icon
// of its type on the type's own colour.
function AssetCover({ asset, onView }: { asset: ListMyAssetsItem; onView: () => void }) {
  const cover = asset.photos[0];
  if (cover === undefined) {
    return (
      <div
        className={cn("grid aspect-video place-items-center rounded-lg", tagTints[asset.typeColor])}
      >
        <AssetTypeIcon name={asset.typeIcon} className="size-10" />
      </div>
    );
  }
  return (
    <button
      type="button"
      aria-label={`View ${formatCount(asset.photos.length, "photo", "photos")} of ${asset.name}`}
      onClick={onView}
      className={cn("group relative aspect-video overflow-hidden rounded-lg", focusRing)}
    >
      <img
        src={cover.url}
        alt=""
        width={640}
        height={360}
        className="size-full object-cover transition-transform duration-200 ease-out motion-safe:group-hover:scale-105"
      />
      {asset.photos.length > 1 ? (
        <span className="absolute end-2 bottom-2 flex items-center gap-1 rounded-full bg-card px-2 py-1 text-xs font-medium tabular-nums">
          <GalleryIcon aria-hidden className="size-4" />
          {asset.photos.length}
        </span>
      ) : null}
    </button>
  );
}

// One asset the viewer holds (AST-40): name, tag, type, condition and assigned since, as a card
// they can recognise the thing by.
function AssetCard({ asset, onView }: { asset: ListMyAssetsItem; onView: () => void }) {
  const facts = [
    { label: "Tag", value: <span className="font-mono text-xs">{asset.tag}</span> },
    { label: "Condition", value: assetConditionLabels[asset.condition] },
    {
      label: "Since",
      value: asset.assignedAt === null ? "—" : <DateText value={asset.assignedAt} />,
    },
  ];
  return (
    <li className="flex min-w-0 flex-col gap-2 rounded-xl bg-card p-2">
      <AssetCover asset={asset} onView={onView} />
      <div className="flex flex-col gap-4 p-2 md:p-4">
        <div className="flex min-w-0 flex-col gap-1">
          <h2 className="text-base font-semibold break-words">{asset.name}</h2>
          <p className="text-sm text-muted-foreground">
            {asset.typeName} · {asset.categoryName}
          </p>
        </div>
        <dl className="grid grid-cols-3 gap-2 text-sm">
          {facts.map((fact) => (
            <div key={fact.label} className="flex min-w-0 flex-col gap-1">
              <dt className="text-xs text-muted-foreground">{fact.label}</dt>
              <dd className="break-words">{fact.value}</dd>
            </div>
          ))}
        </dl>
      </div>
    </li>
  );
}

function CardsSkeleton() {
  return (
    <div aria-hidden className={grid}>
      {["a", "b", "c"].map((key) => (
        <Skeleton key={key} className="h-80 rounded-xl" />
      ))}
    </div>
  );
}

function AssetsBody({
  assets,
  table,
  onView,
}: {
  assets: UseQueryResult<PagedResponseOfListMyAssetsItem>;
  table: TableState;
  onView: (asset: ListMyAssetsItem) => void;
}) {
  if (assets.isPending) {
    return <CardsSkeleton />;
  }
  if (assets.isError) {
    return <ErrorState error={assets.error} onRetry={() => void assets.refetch()} />;
  }
  if (assets.data.total === 0) {
    return (
      <Card>
        {table.narrowed ? (
          <EmptyState
            variant="no-results"
            title="Nothing matches the search."
            onClearFilters={table.clearFilters}
          />
        ) : (
          <EmptyState icon={LaptopMinimalisticIcon} title="No assets assigned to you." />
        )}
      </Card>
    );
  }
  return (
    <ul aria-label="Assets" className={grid}>
      {assets.data.items.map((asset) => (
        <AssetCard key={asset.id} asset={asset} onView={() => onView(asset)} />
      ))}
    </ul>
  );
}

// Assets currently held by the signed-in employee (02-rules/assets.md AST-40). A person holds a
// handful of things, so each is a card with its picture and not a row of a table.
export function MyAssetsPage() {
  const table = useTableState({ defaultSort: "name" });
  const assets = useListMyAssets(table.params);
  const [viewing, setViewing] = useState<ListMyAssetsItem | null>(null);
  const total = assets.data?.total ?? 0;

  return (
    <Page busy={assets.isPending}>
      <PageHeader
        title="My assets"
        description={
          assets.data === undefined || total === 0
            ? undefined
            : `${formatCount(total, "asset", "assets")} assigned to you.`
        }
      />
      <div className="flex flex-col gap-4">
        {total >= searchFrom || table.narrowed ? (
          <DataToolbar table={table} searchLabel="Search my assets" columns={[]} />
        ) : null}
        <AssetsBody assets={assets} table={table} onView={setViewing} />
        {total > table.pageSize ? <DataTableFooter table={table} total={total} /> : null}
      </div>
      {viewing === null ? null : <AssetPhotos asset={viewing} onClose={() => setViewing(null)} />}
    </Page>
  );
}
