"use client";

import { LayersIcon } from "@solar-icons/react/linear/layers";
import { BoxMinimalisticIcon } from "@solar-icons/react/linear/box-minimalistic";
import { AddIcon } from "@solar-icons/react/linear/add";
import { useState } from "react";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { SelectFilter } from "@/components/shared/data-table/select-filter";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { TagDot } from "@/components/shared/tag-dot";
import { Tabs, useTabParam } from "@/components/shared/url-tabs";
import { Button } from "@/components/ui/button";
import { TabsContent } from "@/components/ui/tabs";
import {
  useListAssetCategories,
  useListAssetCategoryOptions,
  useListAssetTypes,
} from "@/lib/api/generated/assets/assets";
import type { ListAssetCategoriesItem, ListAssetTypesItem } from "@/lib/api/generated/model";
import {
  AssetCategoryFormDialog,
  AssetTypeFormDialog,
  DeleteAssetCategoryDialog,
  DeleteAssetTypeDialog,
} from "./asset-category-dialogs";

const categoryColumns: DataTableColumn<ListAssetCategoriesItem>[] = [
  { id: "name", header: "Category", sortKey: "name", cell: (c) => c.name },
  { id: "description", header: "Description", cell: (c) => c.description || "—" },
  { id: "types", header: "Types", align: "end", cell: (c) => c.typeCount },
  { id: "assets", header: "Assets", align: "end", cell: (c) => c.assetCount },
];

const typeColumns: DataTableColumn<ListAssetTypesItem>[] = [
  {
    id: "name",
    header: "Type",
    sortKey: "name",
    cell: (t) => (
      <span className="inline-flex items-center gap-2">
        <TagDot color={t.color} />
        <span>{t.name}</span>
      </span>
    ),
  },
  { id: "category", header: "Category", sortKey: "category", cell: (t) => t.categoryName },
  { id: "icon", header: "Icon", hideable: true, cell: (t) => t.icon.replaceAll("-", " ") },
  { id: "assets", header: "Assets", align: "end", cell: (t) => t.assetCount },
];

function CategoriesTab() {
  const table = useTableState({ defaultSort: "name" });
  const query = useListAssetCategories(table.params);
  const [editing, setEditing] = useState<ListAssetCategoriesItem | "new" | null>(null);
  const [deleting, setDeleting] = useState<ListAssetCategoriesItem | null>(null);

  const addButton = (
    <Button onClick={() => setEditing("new")}>
      <AddIcon aria-hidden />
      Add category
    </Button>
  );

  return (
    <div className="flex flex-col gap-4">
      <div className="flex justify-end">{addButton}</div>
      <DataTable
        columns={categoryColumns}
        query={query}
        table={table}
        searchLabel="Search categories"
        emptyState={{ icon: LayersIcon, title: "No asset categories yet.", action: addButton }}
        rowName={(c) => c.name}
        rowActions={(c) => [
          { label: "Edit", onSelect: () => setEditing(c) },
          { label: "Delete", onSelect: () => setDeleting(c), destructive: true },
        ]}
      />
      {editing !== null && (
        <AssetCategoryFormDialog
          category={editing === "new" ? null : editing}
          onClose={() => setEditing(null)}
        />
      )}
      {deleting !== null && (
        <DeleteAssetCategoryDialog category={deleting} onClose={() => setDeleting(null)} />
      )}
    </div>
  );
}

function TypesTab() {
  const table = useTableState({ defaultSort: "name", filters: { assetCategoryId: {} } });
  const categories = useListAssetCategoryOptions();
  const categoryFilter =
    typeof table.filters["assetCategoryId"] === "string" ? table.filters["assetCategoryId"] : "";
  const query = useListAssetTypes({
    ...table.params,
    assetCategoryId: categoryFilter || undefined,
  });
  const [editing, setEditing] = useState<ListAssetTypesItem | "new" | null>(null);
  const [deleting, setDeleting] = useState<ListAssetTypesItem | null>(null);

  const addButton = (
    <Button onClick={() => setEditing("new")}>
      <AddIcon aria-hidden />
      Add asset type
    </Button>
  );

  return (
    <div className="flex flex-col gap-4">
      <div className="flex justify-end">{addButton}</div>
      <DataTable
        columns={typeColumns}
        query={query}
        table={table}
        searchLabel="Search asset types"
        filters={
          <SelectFilter
            label="Category"
            value={categoryFilter}
            onChange={(next) => table.setFilter("assetCategoryId", next)}
            allLabel="All categories"
            options={(categories.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
          />
        }
        emptyState={{ icon: BoxMinimalisticIcon, title: "No asset types yet.", action: addButton }}
        rowName={(t) => t.name}
        rowActions={(t) => [
          { label: "Edit", onSelect: () => setEditing(t) },
          { label: "Delete", onSelect: () => setDeleting(t), destructive: true },
        ]}
      />
      {editing !== null && (
        <AssetTypeFormDialog
          type={editing === "new" ? null : editing}
          onClose={() => setEditing(null)}
        />
      )}
      {deleting !== null && (
        <DeleteAssetTypeDialog type={deleting} onClose={() => setDeleting(null)} />
      )}
    </div>
  );
}

export function AssetCategoriesPage() {
  const [tab, setTab] = useTabParam("view", "categories");

  return (
    <Page>
      <PageHeader title="Asset categories" tabs={<RouteTabs />} />
      <Tabs
        label="Asset setup"
        value={tab}
        onValueChange={setTab}
        tabs={[
          { value: "categories", label: "Categories" },
          { value: "types", label: "Asset types" },
        ]}
      >
        <TabsContent value="categories">
          <CategoriesTab />
        </TabsContent>
        <TabsContent value="types">
          <TypesTab />
        </TabsContent>
      </Tabs>
    </Page>
  );
}
