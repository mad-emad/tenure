"use client";

import { type QueryKey, useQueryClient } from "@tanstack/react-query";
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

export function useInvalidateLeave() {
  const client = useQueryClient();
  return async ({ requestId, policyId }: { requestId?: string; policyId?: string } = {}) => {
    const keys: QueryKey[] = [
      getGetMyLeaveBalancesQueryKey(),
      getListMyLeaveRequestsQueryKey(),
      getListLeaveRequestsQueryKey(),
      getListTeamLeaveRequestsQueryKey(),
      getGetTeamLeaveCalendarQueryKey(),
      getListLeavePoliciesQueryKey(),
      getListLeavePolicyOptionsQueryKey(),
    ];
    if (requestId) keys.push(getGetLeaveRequestQueryKey(requestId));
    if (policyId) keys.push(getGetLeavePolicyQueryKey(policyId));
    const balancePath = getGetLeaveBalancesQueryKey("").at(0);
    await Promise.all([
      ...keys.map((queryKey) => client.invalidateQueries({ queryKey })),
      client.invalidateQueries({
        predicate: ({ queryKey }) =>
          typeof balancePath === "string" &&
          typeof queryKey[0] === "string" &&
          queryKey[0].startsWith(balancePath),
      }),
    ]);
  };
}
