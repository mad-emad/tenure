// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it } from "vitest";
import {
  getGetEmployeeProfileQueryKey,
  getGetEmployeeQueryKey,
  getGetMyProfileQueryKey,
  getListDirectoryQueryKey,
  getListEmployeesQueryKey,
} from "@/lib/api/generated/people/people";
import { useInvalidatePeople } from "./use-invalidate-people";

afterEach(cleanup);

const list = getListEmployeesQueryKey({ q: "sa", page: 2 });
const directory = getListDirectoryQueryKey({ q: "sa" });
const mine = getGetMyProfileQueryKey();
const samCard = getGetEmployeeQueryKey("sam");
const samProfile = getGetEmployeeProfileQueryKey("sam");
const ozCard = getGetEmployeeQueryKey("oz");

function seededClient() {
  const client = new QueryClient();
  for (const key of [list, directory, mine, samCard, samProfile, ozCard]) {
    client.setQueryData(key, {});
  }
  return client;
}

async function invalidate(client: QueryClient, id?: string) {
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={client}>{children}</QueryClientProvider>
  );
  const { result } = renderHook(() => useInvalidatePeople(id), { wrapper });
  await result.current();
}

const isInvalidated = (client: QueryClient, key: readonly unknown[]) =>
  client.getQueryState(key)?.isInvalidated;

describe("useInvalidatePeople (WEB-18)", () => {
  it("refreshes every list page, the directory and the own profile", async () => {
    const client = seededClient();
    await invalidate(client);
    expect(isInvalidated(client, list)).toBe(true);
    expect(isInvalidated(client, directory)).toBe(true);
    expect(isInvalidated(client, mine)).toBe(true);
    expect(isInvalidated(client, samCard)).toBe(false);
  });

  it("also refreshes the changed person's card and profile, and no one else's", async () => {
    const client = seededClient();
    await invalidate(client, "sam");
    expect(isInvalidated(client, samCard)).toBe(true);
    expect(isInvalidated(client, samProfile)).toBe(true);
    expect(isInvalidated(client, ozCard)).toBe(false);
  });
});
