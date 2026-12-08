"use client";

import { ArrowLeftIcon, HistoryIcon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { DetailList } from "@/components/shared/detail-list";
import { EmptyState } from "@/components/shared/empty-state";
import { ErrorState } from "@/components/shared/error-state";
import { DateText } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { CardSkeleton } from "@/components/shared/skeletons";
import { StatusBadge } from "@/components/shared/status-badge";
import { TagDot } from "@/components/shared/tag-dot";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { useGetAsset } from "@/lib/api/generated/assets/assets";
import type { AssetHistoryItemResponse, AssetResponse } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { assetConditionLabels, assetHistoryLabel } from "../labels";
import { AssetActionDialog, type AssetActionKind } from "./asset-action-dialogs";
import { AssetFormDialog } from "./asset-form-dialog";
import { AssetPhotos } from "./asset-photos";

function AssetHeaderActions({
  asset,
  onEdit,
  onAction,
}: {
  asset: AssetResponse;
  onEdit: () => void;
  onAction: (kind: AssetActionKind) => void;
}) {
  return (
    <>
      {asset.can.assign && <Button onClick={() => onAction("assign")}>Assign</Button>}
      {asset.can.returnAsset && <Button onClick={() => onAction("return")}>Return</Button>}
      {asset.can.backFromMaintenance && (
        <Button onClick={() => onAction("backFromMaintenance")}>Back from maintenance</Button>
      )}
      <Button variant="outline" onClick={onEdit}>
        Edit
      </Button>
      {asset.can.sendToMaintenance && (
        <Button variant="outline" onClick={() => onAction("maintenance")}>
          Send to maintenance
        </Button>
      )}
      {asset.can.markLost && (
        <Button variant="outline" onClick={() => onAction("markLost")}>
          Mark lost
        </Button>
      )}
      {asset.can.dispose && (
        <Button variant="outline" onClick={() => onAction("dispose")}>
          Dispose
        </Button>
      )}
      {asset.can.delete && (
        <Button variant="destructive" onClick={() => onAction("delete")}>
          Delete
        </Button>
      )}
    </>
  );
}

function HolderValue({ holder }: { holder: AssetResponse["holder"] }) {
  if (holder === null) {
    return <>—</>;
  }
  return (
    <div className="flex flex-col gap-1">
      <Link href={routes.person(holder.id)} className="font-medium underline underline-offset-4">
        {holder.name} ({holder.employeeNumber})
      </Link>
      {holder.endDate !== null && (
        <span className="text-xs text-danger-foreground">
          {holder.employmentEnded ? (
            <>
              Employment ended on <DateText value={holder.endDate} /> — recover asset
            </>
          ) : (
            <>
              Employment ends on <DateText value={holder.endDate} />
            </>
          )}
        </span>
      )}
    </div>
  );
}

function AssetDetailsCard({ asset }: { asset: AssetResponse }) {
  const rows = [
    { label: "Status", value: <StatusBadge status={asset.status} /> },
    { label: "Asset tag", value: <span className="font-mono">{asset.tag}</span> },
    { label: "Category", value: asset.categoryName },
    {
      label: "Type",
      value: (
        <span className="inline-flex items-center gap-2">
          <TagDot color={asset.typeColor} />
          {asset.typeName}
        </span>
      ),
    },
    { label: "Condition", value: assetConditionLabels[asset.condition] },
    { label: "Current holder", value: <HolderValue holder={asset.holder} /> },
    { label: "Purchased on", value: <DateText value={asset.purchasedOn} /> },
    {
      label: "Warranty ends",
      value: asset.warrantyExpiresOn === null ? "—" : <DateText value={asset.warrantyExpiresOn} />,
    },
    ...(asset.description
      ? [
          {
            label: "Description",
            value: <span className="whitespace-pre-wrap">{asset.description}</span>,
          },
        ]
      : []),
  ];
  return (
    <Card className="p-4 md:p-6">
      <DetailList rows={rows} />
    </Card>
  );
}

function AssetHistoryCard({ history }: { history: AssetHistoryItemResponse[] }) {
  return (
    <Card className="flex flex-col gap-4 p-4 md:p-6">
      <h2 className="text-base font-semibold">History</h2>
      {history.length === 0 ? (
        <EmptyState icon={HistoryIcon} title="No history recorded." />
      ) : (
        <ol className="flex flex-col gap-3 border-s ps-4 text-sm">
          {history.map((entry) => (
            <li key={entry.id} className="flex flex-col gap-0.5">
              <span className="font-medium">{assetHistoryLabel(entry)}</span>
              <span className="text-xs text-muted-foreground">
                <DateText value={entry.occurredAt} show="dateTime" />
                {entry.actorName ? ` · ${entry.actorName}` : ""}
              </span>
              {entry.note && <p className="text-sm text-muted-foreground">{entry.note}</p>}
            </li>
          ))}
        </ol>
      )}
    </Card>
  );
}

export function AssetDetailPage({ id }: { id: string }) {
  const router = useRouter();
  const query = useGetAsset(id);
  const [editing, setEditing] = useState(false);
  const [action, setAction] = useState<AssetActionKind | null>(null);

  if (query.isPending) {
    return (
      <Page>
        <CardSkeleton />
      </Page>
    );
  }
  if (query.isError) {
    return (
      <Page>
        <ErrorState error={query.error} onRetry={() => void query.refetch()} />
      </Page>
    );
  }

  const asset = query.data;
  return (
    <Page>
      <div className="flex items-center">
        <Button asChild variant="ghost" size="sm">
          <Link href={routes.admin.assets}>
            <ArrowLeftIcon aria-hidden className="size-4 rtl:rotate-180" />
            All assets
          </Link>
        </Button>
      </div>
      <PageHeader
        title={asset.name}
        description={`${asset.tag} · ${asset.categoryName} · ${asset.typeName}`}
        actions={
          <AssetHeaderActions asset={asset} onEdit={() => setEditing(true)} onAction={setAction} />
        }
      />
      <AssetDetailsCard asset={asset} />
      <Card className="p-4 md:p-6">
        <AssetPhotos assetId={asset.id} assetName={asset.name} photos={asset.photos} />
      </Card>
      <AssetHistoryCard history={asset.history} />
      {editing && <AssetFormDialog asset={asset} onClose={() => setEditing(false)} />}
      {action !== null && (
        <AssetActionDialog
          asset={{
            id: asset.id,
            name: asset.name,
            condition: asset.condition,
            holderId: asset.holder?.id ?? null,
          }}
          kind={action}
          onClose={() => setAction(null)}
          onDeleted={() => router.push(routes.admin.assets)}
        />
      )}
    </Page>
  );
}
