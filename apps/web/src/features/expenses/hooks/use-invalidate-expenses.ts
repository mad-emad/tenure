"use client";

import { type QueryKey, useQueryClient } from "@tanstack/react-query";
import {
  getGetExpenseCategoryQueryKey,
  getGetExpenseRequestQueryKey,
  getGetExpenseSummaryQueryKey,
  getListExpenseCategoriesQueryKey,
  getListExpenseCategoryOptionsQueryKey,
  getListExpenseRequestsQueryKey,
  getListMyExpenseRequestsQueryKey,
  getListTeamExpenseRequestsQueryKey,
} from "@/lib/api/generated/expenses/expenses";

export function useInvalidateExpenses() {
  const client = useQueryClient();
  return async (id?: string) => {
    const keys: QueryKey[] = [
      getListExpenseRequestsQueryKey(),
      getListMyExpenseRequestsQueryKey(),
      getListTeamExpenseRequestsQueryKey(),
      getGetExpenseSummaryQueryKey(),
      getListExpenseCategoriesQueryKey(),
    ];
    if (id) keys.push(getGetExpenseRequestQueryKey(id));
    await Promise.all(keys.map((queryKey) => client.invalidateQueries({ queryKey })));
  };
}

export function useInvalidateExpenseCategories() {
  const client = useQueryClient();
  return async (id?: string) => {
    const keys: QueryKey[] = [
      getListExpenseCategoriesQueryKey(),
      getListExpenseCategoryOptionsQueryKey(),
      getListExpenseRequestsQueryKey(),
      getListMyExpenseRequestsQueryKey(),
      getListTeamExpenseRequestsQueryKey(),
      getGetExpenseSummaryQueryKey(),
    ];
    if (id) keys.push(getGetExpenseCategoryQueryKey(id));
    await Promise.all(keys.map((queryKey) => client.invalidateQueries({ queryKey })));
  };
}
