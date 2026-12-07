// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it } from "vitest";
import {
  getGetAboutQueryKey,
  getGetOrgChartQueryKey,
} from "@/lib/api/generated/organization/organization";
import { useInvalidateAbout } from "./use-invalidate-about";

afterEach(cleanup);

describe("useInvalidateAbout (WEB-18)", () => {
  it("refreshes the About page and nothing else", async () => {
    const client = new QueryClient();
    client.setQueryData(getGetAboutQueryKey(), {});
    client.setQueryData(getGetOrgChartQueryKey(), []);
    const wrapper = ({ children }: { children: ReactNode }) => (
      <QueryClientProvider client={client}>{children}</QueryClientProvider>
    );
    const { result } = renderHook(() => useInvalidateAbout(), { wrapper });
    await result.current();
    expect(client.getQueryState(getGetAboutQueryKey())?.isInvalidated).toBe(true);
    expect(client.getQueryState(getGetOrgChartQueryKey())?.isInvalidated).toBe(false);
  });
});
