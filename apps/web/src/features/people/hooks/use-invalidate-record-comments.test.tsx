// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it } from "vitest";
import {
  getGetEmployeeQueryKey,
  getListRecordCommentsQueryKey,
} from "@/lib/api/generated/people/people";
import { useInvalidateRecordComments } from "./use-invalidate-record-comments";

afterEach(cleanup);

describe("useInvalidateRecordComments (WEB-18)", () => {
  it("refreshes every page of comments and leaves the person alone", async () => {
    const client = new QueryClient();
    const firstPage = getListRecordCommentsQueryKey({ employeeId: "e1", page: 1, pageSize: 20 });
    const longer = getListRecordCommentsQueryKey({ employeeId: "e1", page: 1, pageSize: 40 });
    const person = getGetEmployeeQueryKey("e1");
    for (const key of [firstPage, longer, person]) {
      client.setQueryData(key, {});
    }
    const wrapper = ({ children }: { children: ReactNode }) => (
      <QueryClientProvider client={client}>{children}</QueryClientProvider>
    );
    const { result } = renderHook(() => useInvalidateRecordComments(), { wrapper });
    await result.current();
    expect(client.getQueryState(firstPage)?.isInvalidated).toBe(true);
    expect(client.getQueryState(longer)?.isInvalidated).toBe(true);
    expect(client.getQueryState(person)?.isInvalidated).toBe(false);
  });
});
