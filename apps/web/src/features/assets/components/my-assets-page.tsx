"use client";

import { LaptopMinimalisticIcon } from "@solar-icons/react/linear/laptop-minimalistic";
import { GalleryIcon } from "@solar-icons/react/linear/gallery";
import { useMemo, useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { EmptyState } from "@/components/shared/empty-state";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { TagDot } from "@/components/shared/tag-dot";
import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetBody,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useListMyAssets } from "@/lib/api/generated/assets/assets";
import type { ListMyAssetsItem } from "@/lib/api/generated/model";
import { assetConditionLabels } from "../labels";

function AssetPhotosSheet({ asset, onClose }: { asset: ListMyAssetsItem; onClose: () => void }) {
  return (
    <Sheet
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
    >
      <SheetContent side="end">
        <SheetHeader>
          <SheetTitle>{asset.name}</SheetTitle>
          <SheetDescription>
            {asset.tag} · {asset.typeName}
          </SheetDescription>
        </SheetHeader>
        <SheetBody>
          {asset.photos.length === 0 ? (
            <EmptyState icon={GalleryIcon} title="No photos on this asset." />
          ) : (
            <ul className="grid gap-4">
              {asset.photos.map((photo) => (
                <li key={photo.id} className="flex flex-col gap-2">
                  <img
                    src={photo.url}
                    alt={`${asset.name} — ${photo.fileName}`}
                    width={320}
                    height={240}
                    className="h-auto w-full rounded-md border object-cover"
                  />
                  <a
                    href={photo.url}
                    download
                    className="text-sm font-medium underline underline-offset-4"
                  >
                    {photo.fileName}
                  </a>
                </li>
              ))}
            </ul>
          )}
        </SheetBody>
      </SheetContent>
    </Sheet>
  );
}

function buildColumns(
  onViewPhotos: (row: ListMyAssetsItem) => void,
): DataTableColumn<ListMyAssetsItem>[] {
  return [
    {
      id: "name",
      header: "Asset",
      sortKey: "name",
      cell: (row) => (
        <div className="flex items-center gap-2">
          <TagDot color={row.typeColor} />
          <div className="flex min-w-0 flex-col">
            <span className="font-medium break-words">{row.name}</span>
            <span className="text-xs text-muted-foreground">
              {row.categoryName} · {row.typeName}
            </span>
          </div>
        </div>
      ),
    },
    {
      id: "tag",
      header: "Tag",
      sortKey: "tag",
      card: "line",
      cell: (row) => <span className="font-mono text-xs">{row.tag}</span>,
    },
    {
      id: "condition",
      header: "Condition",
      card: "line",
      cell: (row) => assetConditionLabels[row.condition],
    },
    {
      id: "assignedAt",
      header: "Assigned since",
      sortKey: "assignedAt",
      cell: (row) => (row.assignedAt === null ? "—" : <DateText value={row.assignedAt} />),
    },
    {
      id: "photos",
      header: "Photos",
      align: "end",
      card: "hidden",
      cell: (row) =>
        row.photos.length === 0 ? (
          <span className="text-muted-foreground">—</span>
        ) : (
          <Button type="button" variant="ghost" onClick={() => onViewPhotos(row)}>
            <GalleryIcon aria-hidden />
            View ({row.photos.length})
          </Button>
        ),
    },
  ];
}

// Assets currently held by the signed-in employee (02-rules/assets.md AST-40).
export function MyAssetsPage() {
  const table = useTableState({ defaultSort: "name" });
  const query = useListMyAssets(table.params);
  const [viewing, setViewing] = useState<ListMyAssetsItem | null>(null);
  const columns = useMemo(() => buildColumns(setViewing), []);

  return (
    <Page>
      <PageHeader
        title="My assets"
        description="Equipment and company property currently assigned to you."
      />
      <DataTable
        columns={columns}
        query={query}
        table={table}
        searchLabel="Search my assets"
        emptyState={{ icon: LaptopMinimalisticIcon, title: "No assets assigned to you." }}
        rowName={(row) => row.name}
        rowActions={(row) =>
          row.photos.length > 0 ? [{ label: "View photos", onSelect: () => setViewing(row) }] : []
        }
      />
      {viewing !== null && <AssetPhotosSheet asset={viewing} onClose={() => setViewing(null)} />}
    </Page>
  );
}
