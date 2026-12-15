"use client";

import { LaptopMinimalisticIcon } from "@solar-icons/react/linear/laptop-minimalistic";
import { AddIcon } from "@solar-icons/react/linear/add";
import { TrashBinMinimalisticIcon } from "@solar-icons/react/linear/trash-bin-minimalistic";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import type { RowAction } from "@/components/shared/data-table/types";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { StatusBadge } from "@/components/shared/status-badge";
import { TagDot } from "@/components/shared/tag-dot";
import { Button } from "@/components/ui/button";
import { useBulkDeleteAssets, useListAssets } from "@/lib/api/generated/assets/assets";
import { AssetCondition, AssetStatus, type ListAssetsItem } from "@/lib/api/generated/model";
import { problemMessage } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useInvalidateAssets } from "../hooks/use-invalidate-assets";
import { assetConditionLabels } from "../labels";
import { AssetActionDialog, type AssetActionKind } from "./asset-action-dialogs";
import { AssetFormDialog } from "./asset-form-dialog";
import { AssetsFilters, filterText } from "./assets-filters";
import { AssetsSummary } from "./assets-summary";

const conditions = Object.values(AssetCondition);
const statuses = Object.values(AssetStatus);

const columns: DataTableColumn<ListAssetsItem>[] = [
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
    id: "status",
    header: "Status",
    sortKey: "status",
    card: "badge",
    cell: (row) => <StatusBadge status={row.status} />,
  },
  {
    id: "holder",
    header: "Holder",
    card: "line",
    cell: (row) =>
      row.holder === null ? (
        <span className="text-muted-foreground">—</span>
      ) : (
        <div className="flex flex-col break-words">
          <span>{row.holder.name}</span>
          {row.holder.endDate !== null && (
            <span className="text-xs text-danger-foreground">
              {row.holder.employmentEnded ? (
                <>
                  Employment ended on <DateText value={row.holder.endDate} />
                </>
              ) : (
                <>
                  Employment ends on <DateText value={row.holder.endDate} />
                </>
              )}
            </span>
          )}
        </div>
      ),
  },
  {
    id: "condition",
    header: "Condition",
    hideable: true,
    cell: (row) => assetConditionLabels[row.condition],
  },
  {
    id: "purchasedOn",
    header: "Purchased",
    sortKey: "purchasedOn",
    hideable: true,
    cell: (row) => <DateText value={row.purchasedOn} />,
  },
];

const actionEntries: Array<{
  flag: keyof ListAssetsItem["can"];
  label: string;
  kind: AssetActionKind;
  destructive?: boolean;
}> = [
  { flag: "assign", label: "Assign", kind: "assign" },
  { flag: "returnAsset", label: "Return", kind: "return" },
  { flag: "sendToMaintenance", label: "Send to maintenance", kind: "maintenance" },
  { flag: "backFromMaintenance", label: "Back from maintenance", kind: "backFromMaintenance" },
  { flag: "markLost", label: "Mark lost", kind: "markLost" },
  { flag: "dispose", label: "Dispose", kind: "dispose" },
  { flag: "delete", label: "Delete", kind: "delete", destructive: true },
];

function buildRowActions(
  row: ListAssetsItem,
  onEdit: (asset: ListAssetsItem) => void,
  onAction: (asset: ListAssetsItem, kind: AssetActionKind) => void,
): RowAction[] {
  const actions: RowAction[] = [{ label: "Edit", onSelect: () => onEdit(row) }];
  for (const entry of actionEntries) {
    if (row.can[entry.flag]) {
      actions.push({
        label: entry.label,
        onSelect: () => onAction(row, entry.kind),
        destructive: entry.destructive,
      });
    }
  }
  return actions;
}

function BulkDeleteDialog({
  selectedIds,
  open,
  onOpenChange,
  onDeleted,
}: {
  selectedIds: string[];
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onDeleted: () => void;
}) {
  const invalidate = useInvalidateAssets();
  const bulkDelete = useBulkDeleteAssets();
  return (
    <ConfirmDialog
      open={open}
      onOpenChange={(next) => {
        bulkDelete.reset();
        onOpenChange(next);
      }}
      title={`Delete ${selectedIds.length} selected ${selectedIds.length === 1 ? "asset" : "assets"}?`}
      description="Assigned assets cannot be deleted; if any selected asset is assigned, none will be deleted."
      confirmLabel="Delete selected"
      destructive
      pending={bulkDelete.isPending}
      error={bulkDelete.isError ? problemMessage(bulkDelete.error, "asset") : undefined}
      onConfirm={async () => {
        await bulkDelete.mutateAsync({ data: { assetIds: selectedIds } });
        onDeleted();
        await invalidate();
        notify.success("Selected assets deleted.");
      }}
    />
  );
}

const assetFilterConfig = {
  status: {},
  assetCategoryId: {},
  assetTypeId: {},
  condition: {},
  holderId: {},
  holderEnded: {},
};

export function AssetsPage() {
  const table = useTableState({ defaultSort: "name", filters: assetFilterConfig });
  const [selectedIds, setSelectedIds] = useState<string[]>([]);
  const [bulkOpen, setBulkOpen] = useState(false);
  const [editing, setEditing] = useState<ListAssetsItem | "new" | null>(null);
  const [action, setAction] = useState<{ asset: ListAssetsItem; kind: AssetActionKind } | null>(
    null,
  );

  const query = useListAssets({
    ...table.params,
    status: statuses.find((v) => v === table.filters["status"]),
    condition: conditions.find((v) => v === table.filters["condition"]),
    assetCategoryId: filterText(table, "assetCategoryId") || undefined,
    assetTypeId: filterText(table, "assetTypeId") || undefined,
    holderId: filterText(table, "holderId") || undefined,
    holderEnded: table.filters["holderEnded"] === "true" ? true : undefined,
  });

  const addButton = (
    <Button onClick={() => setEditing("new")}>
      <AddIcon aria-hidden />
      Add asset
    </Button>
  );

  return (
    <Page>
      <PageHeader title="Assets" actions={addButton} tabs={<RouteTabs />} />
      <AssetsSummary />
      <DataTable
        columns={columns}
        query={query}
        table={table}
        searchLabel="Search assets by name or tag"
        filters={<AssetsFilters table={table} />}
        emptyState={{ icon: LaptopMinimalisticIcon, title: "No assets yet.", action: addButton }}
        rowName={(row) => row.name}
        rowHref={(row) => routes.admin.asset(row.id)}
        rowActions={(row) =>
          buildRowActions(row, setEditing, (asset, kind) => setAction({ asset, kind }))
        }
        selection={{
          selected: selectedIds,
          onChange: setSelectedIds,
          bulkActions: (
            <Button variant="destructive" onClick={() => setBulkOpen(true)}>
              <TrashBinMinimalisticIcon aria-hidden />
              Delete selected ({selectedIds.length})
            </Button>
          ),
        }}
      />
      {editing !== null && (
        <AssetFormDialog
          asset={editing === "new" ? null : editing}
          onClose={() => setEditing(null)}
        />
      )}
      {action !== null && (
        <AssetActionDialog
          asset={{
            id: action.asset.id,
            name: action.asset.name,
            condition: action.asset.condition,
            holderId: action.asset.holder?.id ?? null,
          }}
          kind={action.kind}
          onClose={() => setAction(null)}
        />
      )}
      <BulkDeleteDialog
        selectedIds={selectedIds}
        open={bulkOpen}
        onOpenChange={setBulkOpen}
        onDeleted={() => setSelectedIds([])}
      />
    </Page>
  );
}
