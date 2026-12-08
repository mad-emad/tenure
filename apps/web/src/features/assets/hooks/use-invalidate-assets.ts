"use client";

import { type QueryKey, useQueryClient } from "@tanstack/react-query";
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

export type InvalidateAssetsTarget = {
  id?: string;
  employeeIds?: string[];
};

export function useInvalidateAssets() {
  const client = useQueryClient();
  return async (target?: InvalidateAssetsTarget) => {
    const keys: QueryKey[] = [
      getListAssetsQueryKey(),
      getListMyAssetsQueryKey(),
      getGetAssetSummaryQueryKey(),
      getListAssetCategoriesQueryKey(),
      getListAssetTypesQueryKey(),
    ];
    if (target?.id) {
      keys.push(getGetAssetQueryKey(target.id));
    }
    for (const employeeId of target?.employeeIds ?? []) {
      keys.push(getListEmployeeAssetHistoryQueryKey(employeeId));
    }
    await Promise.all(keys.map((queryKey) => client.invalidateQueries({ queryKey })));
  };
}

export function useInvalidateAssetCategories() {
  const client = useQueryClient();
  return async (target?: { categoryId?: string; typeId?: string }) => {
    const keys: QueryKey[] = [
      getListAssetCategoriesQueryKey(),
      getListAssetCategoryOptionsQueryKey(),
      getListAssetTypesQueryKey(),
      getListAssetTypeOptionsQueryKey(),
      getListAssetsQueryKey(),
      getListMyAssetsQueryKey(),
      getGetAssetSummaryQueryKey(),
    ];
    if (target?.categoryId) {
      keys.push(getGetAssetCategoryQueryKey(target.categoryId));
    }
    if (target?.typeId) {
      keys.push(getGetAssetTypeQueryKey(target.typeId));
    }
    await Promise.all(keys.map((queryKey) => client.invalidateQueries({ queryKey })));
  };
}
