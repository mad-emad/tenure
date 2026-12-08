// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, expect, it } from "vitest";
import {
  getGetAssetCategoryQueryKey,
  getGetAssetQueryKey,
  getGetAssetSummaryQueryKey,
  getGetAssetTypeQueryKey,
  getListAssetCategoriesQueryKey,
  getListAssetCategoryOptionsQueryKey,
  getListAssetsQueryKey,
  getListAssetTypeOptionsQueryKey,
  getListAssetTypesQueryKey,
  getListEmployeeAssetHistoryQueryKey,
  getListMyAssetsQueryKey,
} from "@/lib/api/generated/assets/assets";
import { getListDepartmentsQueryKey } from "@/lib/api/generated/organization/organization";
import { useInvalidateAssetCategories, useInvalidateAssets } from "./use-invalidate-assets";

afterEach(cleanup);

it("invalidates asset lists, summary, record and affected holder history", async () => {
  const client = new QueryClient();
  const affected = [
    getListAssetsQueryKey({ status: "assigned" }),
    getListMyAssetsQueryKey({ page: 2 }),
    getGetAssetSummaryQueryKey(),
    getListAssetCategoriesQueryKey(),
    getListAssetTypesQueryKey(),
    getGetAssetQueryKey("asset-1"),
    getListEmployeeAssetHistoryQueryKey("emp-1"),
  ];
  const unaffected = [
    getGetAssetQueryKey("asset-2"),
    getListEmployeeAssetHistoryQueryKey("emp-2"),
    getListDepartmentsQueryKey(),
  ];
  for (const key of [...affected, ...unaffected]) client.setQueryData(key, {});
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={client}>{children}</QueryClientProvider>
  );
  const { result } = renderHook(useInvalidateAssets, { wrapper });

  await result.current({ id: "asset-1", employeeIds: ["emp-1"] });

  for (const key of affected) expect(client.getQueryState(key)?.isInvalidated).toBe(true);
  for (const key of unaffected) expect(client.getQueryState(key)?.isInvalidated).toBe(false);
  client.clear();
});

it("invalidates category and type lists, options and affected records", async () => {
  const client = new QueryClient();
  const affected = [
    getListAssetCategoriesQueryKey(),
    getListAssetCategoryOptionsQueryKey(),
    getListAssetTypesQueryKey(),
    getListAssetTypeOptionsQueryKey(),
    getListAssetsQueryKey(),
    getListMyAssetsQueryKey(),
    getGetAssetSummaryQueryKey(),
    getGetAssetCategoryQueryKey("cat-1"),
    getGetAssetTypeQueryKey("type-1"),
  ];
  const unaffected = [
    getGetAssetCategoryQueryKey("cat-2"),
    getGetAssetTypeQueryKey("type-2"),
    getListDepartmentsQueryKey(),
  ];
  for (const key of [...affected, ...unaffected]) client.setQueryData(key, {});
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={client}>{children}</QueryClientProvider>
  );
  const { result } = renderHook(useInvalidateAssetCategories, { wrapper });

  await result.current({ categoryId: "cat-1", typeId: "type-1" });

  for (const key of affected) expect(client.getQueryState(key)?.isInvalidated).toBe(true);
  for (const key of unaffected) expect(client.getQueryState(key)?.isInvalidated).toBe(false);
  client.clear();
});
