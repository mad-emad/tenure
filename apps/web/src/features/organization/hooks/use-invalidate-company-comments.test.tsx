// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it } from "vitest";
import { getListRecordCommentsQueryKey } from "@/lib/api/generated/people/people";
import { useInvalidateCompanyComments } from "./use-invalidate-company-comments";

afterEach(cleanup);

const intl = getListRecordCommentsQueryKey({ companyId: "intl", page: 1, pageSize: 20 });
const intlLonger = getListRecordCommentsQueryKey({ companyId: "intl", page: 1, pageSize: 40 });
const inc = getListRecordCommentsQueryKey({ companyId: "inc", page: 1, pageSize: 20 });
const person = getListRecordCommentsQueryKey({ employeeId: "intl", page: 1, pageSize: 20 });

describe("useInvalidateCompanyComments (WEB-18)", () => {
  it("refreshes every loaded page of the company's comments and no other record's", async () => {
    const client = new QueryClient();
    for (const key of [intl, intlLonger, inc, person]) {
      client.setQueryData(key, {});
    }
    const wrapper = ({ children }: { children: ReactNode }) => (
      <QueryClientProvider client={client}>{children}</QueryClientProvider>
    );
    const { result } = renderHook(() => useInvalidateCompanyComments("intl"), { wrapper });

    await result.current();

    const invalidated = (key: readonly unknown[]) => client.getQueryState(key)?.isInvalidated;
    expect([intl, intlLonger, inc, person].map(invalidated)).toEqual([true, true, false, false]);
  });
});
