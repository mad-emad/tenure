"use client";

import { LaptopMinimalisticIcon } from "@solar-icons/react/linear/laptop-minimalistic";
import { HistoryIcon } from "@solar-icons/react/linear/history";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText } from "@/components/shared/format";
import { TagDot } from "@/components/shared/tag-dot";
import { Tabs, useTabParam } from "@/components/shared/url-tabs";
import { TabsContent } from "@/components/ui/tabs";
import {
  useListAssets,
  useListEmployeeAssetHistory,
  useListMyAssets,
} from "@/lib/api/generated/assets/assets";
import {
  AssetStatus,
  type ListAssetsItem,
  type ListEmployeeAssetHistoryItem,
  type ListMyAssetsItem,
} from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { assetConditionLabels } from "../labels";

const selfColumns: DataTableColumn<ListMyAssetsItem>[] = [
  {
    id: "name",
    header: "Asset",
    sortKey: "name",
    cell: (row) => (
      <span className="inline-flex items-center gap-2">
        <TagDot color={row.typeColor} />
        <span>{row.name}</span>
      </span>
    ),
  },
  {
    id: "tag",
    header: "Tag",
    sortKey: "tag",
    cell: (row) => <span className="font-mono text-xs">{row.tag}</span>,
  },
  { id: "type", header: "Type", cell: (row) => row.typeName },
  { id: "condition", header: "Condition", cell: (row) => assetConditionLabels[row.condition] },
  {
    id: "assignedAt",
    header: "Assigned since",
    sortKey: "assignedAt",
    cell: (row) => (row.assignedAt === null ? "—" : <DateText value={row.assignedAt} />),
  },
];

const adminCurrentColumns: DataTableColumn<ListAssetsItem>[] = [
  {
    id: "name",
    header: "Asset",
    sortKey: "name",
    cell: (row) => (
      <span className="inline-flex items-center gap-2">
        <TagDot color={row.typeColor} />
        <span>{row.name}</span>
      </span>
    ),
  },
  {
    id: "tag",
    header: "Tag",
    sortKey: "tag",
    cell: (row) => <span className="font-mono text-xs">{row.tag}</span>,
  },
  { id: "type", header: "Type", cell: (row) => row.typeName },
  { id: "condition", header: "Condition", cell: (row) => assetConditionLabels[row.condition] },
  {
    id: "assignedAt",
    header: "Assigned since",
    cell: (row) => (row.assignedAt === null ? "—" : <DateText value={row.assignedAt} />),
  },
];

const historyColumns: DataTableColumn<ListEmployeeAssetHistoryItem>[] = [
  { id: "assetName", header: "Asset", sortKey: "assetName", cell: (row) => row.assetName },
  {
    id: "assetTag",
    header: "Tag",
    cell: (row) => <span className="font-mono text-xs">{row.assetTag}</span>,
  },
  { id: "typeName", header: "Type", cell: (row) => row.typeName },
  {
    id: "assignedAt",
    header: "Assigned",
    cell: (row) => (row.assignedAt === null ? "—" : <DateText value={row.assignedAt} />),
  },
  {
    id: "returnedAt",
    header: "Returned",
    sortKey: "returnedAt",
    cell: (row) => <DateText value={row.returnedAt} />,
  },
  { id: "note", header: "Note", hideable: true, cell: (row) => row.note || "—" },
];

function SelfAssetsTab() {
  const table = useTableState({ defaultSort: "name" });
  const query = useListMyAssets(table.params);
  return (
    <section aria-labelledby="assets-tab-heading" className="flex flex-col gap-4">
      <h2 id="assets-tab-heading" className="text-lg font-semibold">
        Assets
      </h2>
      <DataTable
        columns={selfColumns}
        query={query}
        table={table}
        searchLabel="Search my assets"
        emptyState={{ icon: LaptopMinimalisticIcon, title: "No assets currently assigned." }}
        rowName={(row) => row.name}
      />
    </section>
  );
}

function AdminCurrentAssets({ employeeId }: { employeeId: string }) {
  const table = useTableState({ defaultSort: "name" });
  const query = useListAssets({
    ...table.params,
    holderId: employeeId,
    status: AssetStatus.assigned,
  });
  return (
    <DataTable
      columns={adminCurrentColumns}
      query={query}
      table={table}
      searchLabel="Search currently held assets"
      emptyState={{ icon: LaptopMinimalisticIcon, title: "No assets currently held." }}
      rowName={(row) => row.name}
      rowHref={(row) => routes.admin.asset(row.id)}
    />
  );
}

function AdminAssetHistory({ employeeId }: { employeeId: string }) {
  const table = useTableState({ defaultSort: "-returnedAt" });
  const query = useListEmployeeAssetHistory(employeeId, table.params);
  return (
    <DataTable
      columns={historyColumns}
      query={query}
      table={table}
      searchLabel="Search previously held assets"
      emptyState={{ icon: HistoryIcon, title: "No previously held assets." }}
      rowName={(row) => row.assetName}
      rowHref={(row) => routes.admin.asset(row.assetId)}
    />
  );
}

function AdminAssetsTab({ employeeId }: { employeeId: string }) {
  // Nested in the profile's own tabs: keep its `tab`, or switching would leave the Assets tab.
  const [view, setView] = useTabParam("assetsView", "current", { keep: ["tab"] });
  return (
    <section aria-labelledby="assets-tab-heading" className="flex flex-col gap-4">
      <h2 id="assets-tab-heading" className="text-lg font-semibold">
        Assets
      </h2>
      <Tabs
        label="Asset history"
        value={view}
        onValueChange={setView}
        tabs={[
          { value: "current", label: "Currently held" },
          { value: "previous", label: "Previously held" },
        ]}
      >
        <TabsContent value="current">
          <AdminCurrentAssets employeeId={employeeId} />
        </TabsContent>
        <TabsContent value="previous">
          <AdminAssetHistory employeeId={employeeId} />
        </TabsContent>
      </Tabs>
    </section>
  );
}

// The assets tab of a person's private profile (01-product.md M13, AST-31, AST-40, D79).
export function AssetsProfileTab({ employeeId }: { employeeId: string }) {
  const { capabilities } = useSession();
  return capabilities.isAdmin ? <AdminAssetsTab employeeId={employeeId} /> : <SelfAssetsTab />;
}
