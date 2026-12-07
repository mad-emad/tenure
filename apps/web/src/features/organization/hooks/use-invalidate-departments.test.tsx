// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it } from "vitest";
import {
  getGetDepartmentQueryKey,
  getGetOrgChartQueryKey,
  getListDepartmentOptionsQueryKey,
  getListDepartmentsQueryKey,
} from "@/lib/api/generated/organization/organization";
import { useInvalidateDepartments } from "./use-invalidate-departments";

afterEach(cleanup);

const searched = getListDepartmentsQueryKey({ q: "sa", page: 2 });
const options = getListDepartmentOptionsQueryKey();
const research = getGetDepartmentQueryKey("research");
const sales = getGetDepartmentQueryKey("sales");
const chart = getGetOrgChartQueryKey({ departmentId: "research" });

// A client holding a searched list page, the options, two departments and a chart, all fresh.
function seededClient() {
  const client = new QueryClient();
  for (const key of [searched, options, research, sales, chart]) {
    client.setQueryData(key, {});
  }
  return client;
}

async function invalidate(client: QueryClient, id?: string) {
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={client}>{children}</QueryClientProvider>
  );
  const { result } = renderHook(() => useInvalidateDepartments(id), { wrapper });
  await result.current();
}

const isInvalidated = (client: QueryClient, key: readonly unknown[]) =>
  client.getQueryState(key)?.isInvalidated;

describe("useInvalidateDepartments (WEB-18)", () => {
  it("refreshes every list page, the options and the org chart", async () => {
    const client = seededClient();
    await invalidate(client);
    expect(isInvalidated(client, searched)).toBe(true);
    expect(isInvalidated(client, options)).toBe(true);
    expect(isInvalidated(client, chart)).toBe(true);
    expect(isInvalidated(client, research)).toBe(false);
  });

  it("also refreshes the changed department, and no other", async () => {
    const client = seededClient();
    await invalidate(client, "research");
    expect(isInvalidated(client, searched)).toBe(true);
    expect(isInvalidated(client, research)).toBe(true);
    expect(isInvalidated(client, sales)).toBe(false);
  });
});
