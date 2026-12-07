// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { getGetOrganizationSettingsQueryKey } from "@/lib/api/generated/organization/organization";
import { useInvalidateSettings } from "./use-invalidate-settings";

const refresh = vi.fn();
vi.mock("next/navigation", () => ({ useRouter: () => ({ refresh }) }));

afterEach(cleanup);

describe("useInvalidateSettings (WEB-18, WEB-21)", () => {
  it("refreshes the settings and re-reads the session for the sidebar", async () => {
    const client = new QueryClient();
    client.setQueryData(getGetOrganizationSettingsQueryKey(), {});
    const wrapper = ({ children }: { children: ReactNode }) => (
      <QueryClientProvider client={client}>{children}</QueryClientProvider>
    );
    const { result } = renderHook(() => useInvalidateSettings(), { wrapper });
    await result.current();
    expect(client.getQueryState(getGetOrganizationSettingsQueryKey())?.isInvalidated).toBe(true);
    expect(refresh).toHaveBeenCalledOnce();
  });
});
