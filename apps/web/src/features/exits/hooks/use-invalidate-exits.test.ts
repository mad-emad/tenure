import { expect, it } from "vitest";
import { getGetEmployeeProfileQueryKey } from "@/lib/api/generated/people/people";
import { getGetMyExitQueryKey, getGetExitCountsQueryKey } from "@/lib/api/generated/exits/exits";
import { exitKeys } from "./use-invalidate-exits";
it("refreshes the affected profile, personal request and admin counts", () => {
  const keys = exitKeys("request", "employee");
  expect(keys).toContainEqual(getGetEmployeeProfileQueryKey("employee"));
  expect(keys).toContainEqual(getGetMyExitQueryKey());
  expect(keys).toContainEqual(getGetExitCountsQueryKey());
});
