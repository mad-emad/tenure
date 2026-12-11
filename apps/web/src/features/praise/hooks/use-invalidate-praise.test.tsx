// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, expect, it } from "vitest";
import { getListMyNotificationsQueryKey } from "@/lib/api/generated/notifications/notifications";
import { getListDepartmentsQueryKey } from "@/lib/api/generated/organization/organization";
import { getGetPraiseQueryKey, getListPraiseQueryKey } from "@/lib/api/generated/praise/praise";
import { useInvalidatePraise } from "./use-invalidate-praise";

afterEach(cleanup);

it("invalidates praise queries and notifications without touching unrelated queries", async () => {
  const client = new QueryClient();
  const listKey = getListPraiseQueryKey({ page: 1 });
  const itemKey = getGetPraiseQueryKey("p-1");
  const notifKey = getListMyNotificationsQueryKey();
  const otherKey = getListDepartmentsQueryKey();
  for (const key of [listKey, itemKey, notifKey, otherKey]) {
    client.setQueryData(key, {});
  }
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={client}>{children}</QueryClientProvider>
  );
  const { result } = renderHook(useInvalidatePraise, { wrapper });
  await result.current("p-1");

  expect(client.getQueryState(listKey)?.isInvalidated).toBe(true);
  expect(client.getQueryState(itemKey)?.isInvalidated).toBe(true);
  expect(client.getQueryState(notifKey)?.isInvalidated).toBe(true);
  expect(client.getQueryState(otherKey)?.isInvalidated).toBe(false);
  client.clear();
});
