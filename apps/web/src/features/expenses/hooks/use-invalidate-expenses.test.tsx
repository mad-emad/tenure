// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, expect, it } from "vitest";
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
import { getListDepartmentsQueryKey } from "@/lib/api/generated/organization/organization";
import { useInvalidateExpenseCategories, useInvalidateExpenses } from "./use-invalidate-expenses";

afterEach(cleanup);

const id = "expense-1";
const shared = [
  getListExpenseRequestsQueryKey({ status: "waiting" }),
  getListMyExpenseRequestsQueryKey({ page: 2 }),
  getListTeamExpenseRequestsQueryKey(),
  getGetExpenseSummaryQueryKey({ from: "2027-05-01" }),
  getListExpenseCategoriesQueryKey({ page: 2 }),
];

it.each([
  ["expense", useInvalidateExpenses, getGetExpenseRequestQueryKey, []],
  [
    "category",
    useInvalidateExpenseCategories,
    getGetExpenseCategoryQueryKey,
    [getListExpenseCategoryOptionsQueryKey()],
  ],
] as const)(
  "refreshes %s lists and the changed record",
  async (_label, useInvalidate, recordKey, options) => {
    const client = new QueryClient();
    const affected = [...shared, ...options, recordKey(id)];
    const unaffected = [recordKey("another"), getListDepartmentsQueryKey()];
    for (const key of [...affected, ...unaffected]) client.setQueryData(key, {});
    const wrapper = ({ children }: { children: ReactNode }) => (
      <QueryClientProvider client={client}>{children}</QueryClientProvider>
    );
    const { result } = renderHook(useInvalidate, { wrapper });

    await result.current(id);

    for (const key of affected) expect(client.getQueryState(key)?.isInvalidated).toBe(true);
    for (const key of unaffected) expect(client.getQueryState(key)?.isInvalidated).toBe(false);
    client.clear();
  },
);
