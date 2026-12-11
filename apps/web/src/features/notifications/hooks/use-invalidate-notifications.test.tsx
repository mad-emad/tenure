// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, expect, it } from "vitest";
import { getListMyNotificationsQueryKey } from "@/lib/api/generated/notifications/notifications";
import { getListDepartmentsQueryKey } from "@/lib/api/generated/organization/organization";
import { useInvalidateNotifications } from "./use-invalidate-notifications";

afterEach(cleanup);

it("invalidates all notification queries without touching other modules", async () => {
  const client = new QueryClient();
  const bellKey = getListMyNotificationsQueryKey({ page: 1, pageSize: 10 });
  const unreadKey = getListMyNotificationsQueryKey({ page: 1, pageSize: 20, unread: true });
  const otherKey = getListDepartmentsQueryKey();
  client.setQueryData(bellKey, {});
  client.setQueryData(unreadKey, {});
  client.setQueryData(otherKey, {});

  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={client}>{children}</QueryClientProvider>
  );
  const { result } = renderHook(useInvalidateNotifications, { wrapper });
  await result.current();

  expect(client.getQueryState(bellKey)?.isInvalidated).toBe(true);
  expect(client.getQueryState(unreadKey)?.isInvalidated).toBe(true);
  expect(client.getQueryState(otherKey)?.isInvalidated).toBe(false);
  client.clear();
});
