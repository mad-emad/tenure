// @vitest-environment happy-dom
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, expect, it } from "vitest";
import {
  getGetLeaveBalancesQueryKey,
  getGetLeavePolicyQueryKey,
  getGetLeaveRequestQueryKey,
  getGetMyLeaveBalancesQueryKey,
  getGetTeamLeaveCalendarQueryKey,
  getListLeavePoliciesQueryKey,
  getListLeavePolicyOptionsQueryKey,
  getListLeaveRequestsQueryKey,
  getListMyLeaveRequestsQueryKey,
  getListTeamLeaveRequestsQueryKey,
} from "@/lib/api/generated/leave/leave";
import { getListDepartmentsQueryKey } from "@/lib/api/generated/organization/organization";
import { useInvalidateLeave } from "./use-invalidate-leave";

afterEach(cleanup);

it("refreshes leave lists, options, calendars, balances and changed records", async () => {
  const client = new QueryClient();
  const requestId = "leave-1";
  const policyId = "policy-1";
  const affected = [
    getGetLeaveBalancesQueryKey("person-1"),
    getGetLeaveBalancesQueryKey("person-2"),
    getGetMyLeaveBalancesQueryKey(),
    getGetTeamLeaveCalendarQueryKey(),
    getListLeavePoliciesQueryKey(),
    getListLeavePolicyOptionsQueryKey(),
    getListLeaveRequestsQueryKey({ page: 2 }),
    getListMyLeaveRequestsQueryKey(),
    getListTeamLeaveRequestsQueryKey(),
    getGetLeaveRequestQueryKey(requestId),
    getGetLeavePolicyQueryKey(policyId),
  ];
  const unaffected = [
    getGetLeaveRequestQueryKey("another"),
    getGetLeavePolicyQueryKey("another"),
    getListDepartmentsQueryKey(),
  ];
  for (const key of [...affected, ...unaffected]) client.setQueryData(key, {});
  const wrapper = ({ children }: { children: ReactNode }) => (
    <QueryClientProvider client={client}>{children}</QueryClientProvider>
  );
  const { result } = renderHook(useInvalidateLeave, { wrapper });

  await result.current({ requestId, policyId });

  for (const key of affected) expect(client.getQueryState(key)?.isInvalidated).toBe(true);
  for (const key of unaffected) expect(client.getQueryState(key)?.isInvalidated).toBe(false);
  client.clear();
});
