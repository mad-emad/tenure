// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it } from "vitest";
import {
  getGetCompanyQueryKey,
  getListCompaniesQueryKey,
  getListCompanyOptionsQueryKey,
} from "@/lib/api/generated/organization/organization";
import { useInvalidateCompanies } from "./use-invalidate-companies";

afterEach(cleanup);

const filtered = getListCompaniesQueryKey({ parentCompanyId: "inc", page: 2 });
const options = getListCompanyOptionsQueryKey();
const inc = getGetCompanyQueryKey("inc");
const intl = getGetCompanyQueryKey("intl");

function seededClient() {
  const client = new QueryClient();
  for (const key of [filtered, options, inc, intl]) {
    client.setQueryData(key, {});
  }
  return client;
}

async function invalidate(client: QueryClient, id?: string) {
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={client}>{children}</QueryClientProvider>
  );
  const { result } = renderHook(() => useInvalidateCompanies(id), { wrapper });
  await result.current();
}

const isInvalidated = (client: QueryClient, key: readonly unknown[]) =>
  client.getQueryState(key)?.isInvalidated;

describe("useInvalidateCompanies (WEB-18)", () => {
  it("refreshes every list page and the options", async () => {
    const client = seededClient();
    await invalidate(client);
    expect(isInvalidated(client, filtered)).toBe(true);
    expect(isInvalidated(client, options)).toBe(true);
    expect(isInvalidated(client, inc)).toBe(false);
  });

  it("also refreshes the changed company, and no other", async () => {
    const client = seededClient();
    await invalidate(client, "intl");
    expect(isInvalidated(client, intl)).toBe(true);
    expect(isInvalidated(client, inc)).toBe(false);
  });
});
